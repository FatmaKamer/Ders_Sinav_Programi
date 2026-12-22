using System;
using System.Collections.Generic;
using System.Linq;
using Ders_Sinav_Programi.Algorithm.Models;
using Ders_Sinav_Programi.Algorithm.Solution;

namespace Ders_Sinav_Programi.Algorithm.Operators
{
    public static class InitialExamSolutionGenerator
    {
        public static ExamSolution Generate(
            List<Exam> exams,
            List<Room> rooms,
            List<Gozetmen> gozetmenler,
            DateTime startDate,
            DateTime endDate,
            int sinavTipiId)
        {
            var solution = new ExamSolution();
            var random = new Random();

            // Gün listesi
            var days = new List<DateTime>();
            for (var d = startDate; d <= endDate; d = d.AddDays(1))
                days.Add(d);

            // Sınav saatleri: 09:00, 11:00, 14:00, 16:00 (2'şer saatlik bloklar)
            var startTimes = new[] { new TimeSpan(9, 0, 0), new TimeSpan(11, 0, 0), new TimeSpan(14, 0, 0), new TimeSpan(16, 0, 0) };

            foreach (var exam in exams)
            {
                var day = days[random.Next(days.Count)];
                var startTime = startTimes[random.Next(startTimes.Length)];
                var endTime = startTime.Add(TimeSpan.FromMinutes(exam.Duration));
                var room = rooms[random.Next(rooms.Count)];

                var g1 = gozetmenler[random.Next(gozetmenler.Count)];
                Gozetmen g2 = gozetmenler[random.Next(gozetmenler.Count)];
                while (g2.Id == g1.Id)
                    g2 = gozetmenler[random.Next(gozetmenler.Count)];

                solution.Entries.Add(new ExamEntry
                {
                    ExamId = exam.Id,
                    CourseId = exam.CourseId,
                    ExamDate = day,
                    StartTime = startTime,
                    EndTime = endTime,
                    RoomId = room.Id,
                    Gozetmen1Id = g1.Id,
                    Gozetmen2Id = g2.Id,
                    Duration = exam.Duration
                });
            }
            return solution;
        }
    }
}