using System;
using System.Collections.Generic;
using System.Linq;
using Ders_Sinav_Programi.Algorithm.Fitness;
using Ders_Sinav_Programi.Algorithm.Models;
using Ders_Sinav_Programi.Algorithm.Operators;
using Ders_Sinav_Programi.Algorithm.Solution;

namespace Ders_Sinav_Programi.Algorithm
{
    public class MboSolver
    {
        public int PopulationSize { get; set; } = 10;
        public int NeighborsPerBird { get; set; } = 5;
        public int SharedNeighbors { get; set; } = 2;
        public int MaxTours { get; set; } = 2000;

        public double InitialTemperature { get; set; } = 50.0;
        public double CoolingRate { get; set; } = 0.999;

        private Random _random = new Random();

        public ScheduleSolution Solve(List<Course> courses, List<Room> rooms, List<TimeSlot> timeSlots, List<string> activeConstraints, HashSet<string> unavailableSlots,Dictionary<string, string> constraintParams, Dictionary<int, (int Agirlik, bool Hard)> teacherWeights,List<OccupiedResource> externalOccupied)
        {
            Console.WriteLine("MBO + SA Hibrit Algoritması Başlıyor...");

            List<ScheduleSolution> population = new List<ScheduleSolution>();
            for (int i = 0; i < PopulationSize; i++)
            {
                var bird = InitialSolutionGenerator.Generate(courses, rooms, timeSlots);
                FitnessCalculator.Evaluate(bird, courses, rooms, activeConstraints, unavailableSlots, constraintParams, teacherWeights, externalOccupied);
                population.Add(bird);
            }

            SortPopulation(population);

            var bestSolution = population[0].Clone();
            double temperature = InitialTemperature;

            Console.WriteLine($"Başlangıç En İyi Hard: {bestSolution.HardViolations}, Soft: {bestSolution.SoftCost}");

            for (int tour = 0; tour < MaxTours; tour++)
            {
                List<ScheduleSolution> leaderSharedNeighbors = new List<ScheduleSolution>();

                for (int k = 0; k < NeighborsPerBird; k++)
                {
                    var neighbor = NeighborhoodOperators.GenerateNeighbor(population[0], courses, rooms, timeSlots);
                    FitnessCalculator.Evaluate(neighbor, courses, rooms, activeConstraints, unavailableSlots, constraintParams, teacherWeights, externalOccupied);
                    leaderSharedNeighbors.Add(neighbor);
                }

                leaderSharedNeighbors = leaderSharedNeighbors
                    .OrderBy(s => s.HardViolations)
                    .ThenBy(s => s.SoftCost)
                    .ToList();

                TryAcceptNewSolution(population, 0, leaderSharedNeighbors[0], temperature);

                int shareIndex = 0;
                for (int i = 1; i < PopulationSize; i++)
                {
                    List<ScheduleSolution> candidates = new List<ScheduleSolution>();

                    for (int x = 0; x < SharedNeighbors && shareIndex < leaderSharedNeighbors.Count; x++)
                    {
                        candidates.Add(leaderSharedNeighbors[shareIndex]);
                        shareIndex++;
                    }

                    for (int k = SharedNeighbors; k < NeighborsPerBird; k++)
                    {
                        var neighbor = NeighborhoodOperators.GenerateNeighbor(population[i], courses, rooms, timeSlots);
                        FitnessCalculator.Evaluate(neighbor, courses, rooms, activeConstraints, unavailableSlots, constraintParams, teacherWeights, externalOccupied);
                        candidates.Add(neighbor);
                    }

                    var bestCandidate = candidates
                        .OrderBy(s => s.HardViolations)
                        .ThenBy(s => s.SoftCost)
                        .First();

                    TryAcceptNewSolution(population, i, bestCandidate, temperature);
                }

                SortPopulation(population);

                if (IsBetter(population[0], bestSolution))
                {
                    bestSolution = population[0].Clone();
                }

                temperature *= CoolingRate;

                if (tour % 100 == 0)
                {
                    Console.WriteLine($"Tur {tour,4}: Sıcaklık: {temperature,5:F2} | En İyi Hard: {bestSolution.HardViolations} | En İyi Soft: {bestSolution.SoftCost}");
                }

                if (bestSolution.HardViolations == 0 && bestSolution.SoftCost == 0)
                {
                    Console.WriteLine($"\n[MÜKEMMEL ÇÖZÜM] Tur {tour}'da Hard=0 ve Soft=0 bulundu!");
                    break;
                }
            }

            return bestSolution;
        }

        private void TryAcceptNewSolution(List<ScheduleSolution> population, int birdIndex, ScheduleSolution candidate, double temperature)
        {
            var current = population[birdIndex];

            int deltaHard = candidate.HardViolations - current.HardViolations;
            int deltaSoft = candidate.SoftCost - current.SoftCost;

            bool accept = false;

            if (deltaHard < 0) accept = true;
            else if (deltaHard > 0) accept = false;
            else
            {
                if (deltaSoft <= 0) accept = true;
                else
                {
                    double probability = Math.Exp(-deltaSoft / temperature);
                    if (_random.NextDouble() < probability) accept = true;
                }
            }

            if (accept)
            {
                population[birdIndex] = candidate.Clone();
            }
        }

        private void SortPopulation(List<ScheduleSolution> population)
        {
            population.Sort((a, b) =>
            {
                if (a.HardViolations != b.HardViolations)
                    return a.HardViolations.CompareTo(b.HardViolations);
                return a.SoftCost.CompareTo(b.SoftCost);
            });
        }

        private bool IsBetter(ScheduleSolution a, ScheduleSolution b)
        {
            if (a.HardViolations != b.HardViolations)
                return a.HardViolations < b.HardViolations;
            return a.SoftCost < b.SoftCost;
        }
    }
}