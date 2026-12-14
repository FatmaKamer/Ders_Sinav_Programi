using System;
using System.Collections.Generic;
using System.Linq;
using Ders_Sinav_Programi.Algorithm.Fitness;
using Ders_Sinav_Programi.Algorithm.Models;
using Ders_Sinav_Programi.Algorithm.Operators;
using Ders_Sinav_Programi.Algorithm.Solution;

namespace Ders_Sinav_Programi.Algorithm
{
    public class SimulatedAnnealing
    {
        public double InitialTemperature { get; set; } = 100.0;
        public double CoolingRate { get; set; } = 0.999;
        public int MaxIterations { get; set; } = 10000;

        public ScheduleSolution Solve(List<Course> courses, List<Room> rooms, List<TimeSlot> timeSlots, List<string> activeConstraints, HashSet<string> unavailableSlots, Dictionary<string, string> constraintParams, Dictionary<int, (int Agirlik, bool Hard)> teacherWeights, List<OccupiedResource> externalOccupied)
        {
            var currentSolution = InitialSolutionGenerator.Generate(courses, rooms, timeSlots);
            FitnessCalculator.Evaluate(currentSolution, courses, rooms, activeConstraints, unavailableSlots, constraintParams, teacherWeights, externalOccupied);

            var bestSolution = currentSolution.Clone();
            double currentTemperature = InitialTemperature;

            Console.WriteLine($"Başlangıç Hard: {currentSolution.HardViolations}, Soft: {currentSolution.SoftCost}");

            for (int i = 0; i < MaxIterations; i++)
            {

                var neighbor = NeighborhoodOperators.GenerateNeighbor(currentSolution, courses, rooms, timeSlots);
                FitnessCalculator.Evaluate(neighbor, courses, rooms, activeConstraints, unavailableSlots, constraintParams, teacherWeights, externalOccupied);


                int deltaHard = neighbor.HardViolations - currentSolution.HardViolations;
                int deltaSoft = neighbor.SoftCost - currentSolution.SoftCost;

                bool accept = false;

                if (deltaHard < 0) accept = true;
                else if (deltaHard > 0) accept = false;
                else if (deltaHard == 0)
                {
                    if (deltaSoft <= 0) accept = true;
                    else
                    {
                        double probability = Math.Exp(-deltaSoft / currentTemperature);
                        if (new Random().NextDouble() < probability) accept = true;
                    }
                }

                if (accept)
                {
                    currentSolution = neighbor;

                    if (currentSolution.HardViolations < bestSolution.HardViolations ||
                       (currentSolution.HardViolations == bestSolution.HardViolations && currentSolution.SoftCost < bestSolution.SoftCost))
                    {
                        bestSolution = currentSolution.Clone();
                    }
                }

                currentTemperature *= CoolingRate;

                if (i % 1000 == 0)
                {
                    Console.WriteLine($"İterasyon {i,5}: Sıcaklık: {currentTemperature,5:F2} | Mevcut Hard: {currentSolution.HardViolations} | En İyi Hard: {bestSolution.HardViolations}");
                }
            }

            return bestSolution;
        }
    }
}