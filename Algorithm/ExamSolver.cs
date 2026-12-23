using System;
using System.Collections.Generic;
using System.Linq;
using Ders_Sinav_Programi.Algorithm.Fitness;
using Ders_Sinav_Programi.Algorithm.Models;
using Ders_Sinav_Programi.Algorithm.Operators;
using Ders_Sinav_Programi.Algorithm.Solution;

namespace Ders_Sinav_Programi.Algorithm
{
    public class ExamSolver
    {
        public int PopulationSize { get; set; } = 10;
        public int NeighborsPerBird { get; set; } = 5;
        public int SharedNeighbors { get; set; } = 2;
        public int MaxTours { get; set; } = 2000;
        public double InitialTemperature { get; set; } = 50.0;
        public double CoolingRate { get; set; } = 0.99;

        private Random _random = new Random();

        public ExamSolution Solve(
            List<Exam> exams,
            List<Room> rooms,
            List<Gozetmen> gozetmenler,
            DateTime startDate,
            DateTime endDate,
            List<string> activeConstraints,
            List<OccupiedExamResource> externalOccupied,
            int sinavTipiId)
        {
            Console.WriteLine("Sınav MBO + SA Hibrit Algoritması Başlıyor...");

            var population = new List<ExamSolution>();
            for (int i = 0; i < PopulationSize; i++)
            {
                var bird = InitialExamSolutionGenerator.Generate(exams, rooms, gozetmenler, startDate, endDate, sinavTipiId);
                ExamFitnessCalculator.Evaluate(bird, exams, rooms, gozetmenler, activeConstraints, externalOccupied, sinavTipiId);
                population.Add(bird);
            }

            SortPopulation(population);
            var bestSolution = population[0].Clone();
            double temperature = InitialTemperature;

            Console.WriteLine($"Başlangıç En İyi Hard: {bestSolution.HardViolations}, Soft: {bestSolution.SoftCost}");

            for (int tour = 0; tour < MaxTours; tour++)
            {
                var leaderSharedNeighbors = new List<ExamSolution>();

                for (int k = 0; k < NeighborsPerBird; k++)
                {
                    var neighbor = GenerateNeighbor(population[0], exams, rooms, gozetmenler, startDate, endDate);
                    ExamFitnessCalculator.Evaluate(neighbor, exams, rooms, gozetmenler, activeConstraints, externalOccupied, sinavTipiId);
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
                    var candidates = new List<ExamSolution>();
                    for (int x = 0; x < SharedNeighbors && shareIndex < leaderSharedNeighbors.Count; x++)
                    {
                        candidates.Add(leaderSharedNeighbors[shareIndex]);
                        shareIndex++;
                    }

                    for (int k = SharedNeighbors; k < NeighborsPerBird; k++)
                    {
                        var neighbor = GenerateNeighbor(population[i], exams, rooms, gozetmenler, startDate, endDate);
                        ExamFitnessCalculator.Evaluate(neighbor, exams, rooms, gozetmenler, activeConstraints, externalOccupied, sinavTipiId);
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
                    bestSolution = population[0].Clone();

                temperature *= CoolingRate;

                if (tour % 100 == 0)
                    Console.WriteLine($"Tur {tour,4}: Sıcaklık: {temperature,5:F2} | En İyi Hard: {bestSolution.HardViolations} | En İyi Soft: {bestSolution.SoftCost}");

                if (bestSolution.HardViolations == 0 && bestSolution.SoftCost == 0)
                {
                    Console.WriteLine($"\n[MÜKEMMEL ÇÖZÜM] Tur {tour}'da Hard=0 ve Soft=0 bulundu!");
                    break;
                }
            }

            return bestSolution;
        }

        private ExamSolution GenerateNeighbor(
    ExamSolution current,
    List<Exam> exams,
    List<Room> rooms,
    List<Gozetmen> gozetmenler,
    DateTime startDate,
    DateTime endDate)
        {
            var neighbor = current.Clone();
            if (neighbor.Entries.Count == 0) return neighbor;

            var random = new Random();
            var days = new List<DateTime>();
            for (var d = startDate; d <= endDate; d = d.AddDays(1))
                days.Add(d);

            var startTimes = new[] { new TimeSpan(9, 0, 0), new TimeSpan(11, 0, 0), new TimeSpan(14, 0, 0), new TimeSpan(16, 0, 0) };
            var entry = neighbor.Entries[random.Next(neighbor.Entries.Count)];

            int op = random.Next(4);
            if (op == 0)
            {
                entry.ExamDate = days[random.Next(days.Count)];
            }
            else if (op == 1)
            {
                var st = startTimes[random.Next(startTimes.Length)];
                entry.StartTime = st;
                entry.EndTime = st.Add(TimeSpan.FromMinutes(entry.Duration));
            }
            else if (op == 2)
            {
                entry.RoomId = rooms[random.Next(rooms.Count)].Id;
            }
            else
            {
                var g = gozetmenler[random.Next(gozetmenler.Count)];
                if (random.Next(2) == 0)
                {
                    if (g.Id != entry.Gozetmen2Id) entry.Gozetmen1Id = g.Id;
                }
                else
                {
                    if (g.Id != entry.Gozetmen1Id) entry.Gozetmen2Id = g.Id;
                }
            }

            return neighbor;
        }

        private void TryAcceptNewSolution(List<ExamSolution> population, int birdIndex, ExamSolution candidate, double temperature)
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

            if (accept) population[birdIndex] = candidate.Clone();
        }

        private void SortPopulation(List<ExamSolution> population)
        {
            population.Sort((a, b) =>
            {
                if (a.HardViolations != b.HardViolations)
                    return a.HardViolations.CompareTo(b.HardViolations);
                return a.SoftCost.CompareTo(b.SoftCost);
            });
        }

        private bool IsBetter(ExamSolution a, ExamSolution b)
        {
            if (a.HardViolations != b.HardViolations)
                return a.HardViolations < b.HardViolations;
            return a.SoftCost < b.SoftCost;
        }
    }
}