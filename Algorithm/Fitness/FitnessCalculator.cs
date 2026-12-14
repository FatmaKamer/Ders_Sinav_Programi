using System;
using System.Collections.Generic;
using System.Linq;
using Ders_Sinav_Programi.Algorithm.Models;
using Ders_Sinav_Programi.Algorithm.Solution;
using System.Text.Json;

namespace Ders_Sinav_Programi.Algorithm.Fitness
{
    public static class FitnessCalculator
    {
        public static void Evaluate(ScheduleSolution solution, List<Course> courses, List<Room> rooms, List<string> activeConstraints, HashSet<string> unavailableSlots, Dictionary<string, string> constraintParams, Dictionary<int, (int Agirlik, bool Hard)> teacherWeights, List<OccupiedResource> externalOccupied)
        {
            int hardViolations = 0;
            int softCost = 0;

            if (activeConstraints.Contains("G1"))
            {
                foreach (var entry1 in solution.Entries)
                {
                    var course1 = courses.First(c => c.Id == entry1.CourseId);
                    foreach (var entry2 in solution.Entries)
                    {
                        if (entry1 == entry2) continue;
                        var course2 = courses.First(c => c.Id == entry2.CourseId);
                        if (course1.TeacherId == course2.TeacherId && IsOverlapping(entry1, entry2))
                            hardViolations++;
                    }
                }
                foreach (var entry in solution.Entries)
                {
                    var course = courses.First(c => c.Id == entry.CourseId);
                    for (int i = 0; i < entry.Duration; i++)
                    {
                        int currentHour = entry.StartHour + i;
                        if (externalOccupied.Any(o => o.TeacherId == course.TeacherId && o.Day == entry.Day && o.Hour == currentHour))
                            hardViolations += 2;
                    }
                }
            }

            if (activeConstraints.Contains("G3"))
            {
                foreach (var entry1 in solution.Entries)
                {
                    var course1 = courses.First(c => c.Id == entry1.CourseId);
                    foreach (var entry2 in solution.Entries)
                    {
                        if (entry1 == entry2) continue;
                        var course2 = courses.First(c => c.Id == entry2.CourseId);
                        if (course1.StudentGroupId == course2.StudentGroupId && IsOverlapping(entry1, entry2))
                            hardViolations++;
                    }
                }
            }

            if (activeConstraints.Contains("G2"))
            {
                foreach (var entry1 in solution.Entries)
                {
                    foreach (var entry2 in solution.Entries)
                    {
                        if (entry1 == entry2) continue;
                        if (entry1.RoomId == entry2.RoomId && IsOverlapping(entry1, entry2))
                            hardViolations++;
                    }
                }
                foreach (var entry in solution.Entries)
                {
                    for (int i = 0; i < entry.Duration; i++)
                    {
                        int currentHour = entry.StartHour + i;
                        if (externalOccupied.Any(o => o.RoomId == entry.RoomId && o.Day == entry.Day && o.Hour == currentHour))
                            hardViolations += 2;
                    }
                }
            }

            foreach (var entry in solution.Entries)
            {
                var course = courses.First(c => c.Id == entry.CourseId);
                var room = rooms.First(r => r.Id == entry.RoomId);

                if (activeConstraints.Contains("G4") && room.Capacity < course.StudentCount)
                    hardViolations++;

                if (activeConstraints.Contains("G5") && course.IsLab != room.IsLab)
                    hardViolations++;

                if (activeConstraints.Contains("G7") && constraintParams.ContainsKey("G7"))
                {
                    var param = JsonSerializer.Deserialize<Dictionary<string, string>>(constraintParams["G7"]);
                    string baslangic = param["baslangic"];
                    string bitis = param["bitis"];

                    int baslangicSaat = int.Parse(baslangic.Split(':')[0]);
                    int bitisSaat = int.Parse(bitis.Split(':')[0]);

                    int engelBaslangic = baslangicSaat - 7;
                    int engelBitis = bitisSaat - 7;

                    for (int i = 0; i < entry.Duration; i++)
                    {
                        int currentHour = entry.StartHour + i;
                        if (currentHour >= engelBaslangic && currentHour < engelBitis)
                        {
                            hardViolations++;
                        }
                    }
                }

                if (activeConstraints.Contains("G6"))
                {
                    for (int i = 0; i < entry.Duration; i++)
                    {
                        int currentHour = entry.StartHour + i;
                        string key = $"{course.TeacherId}-{entry.Day}-{currentHour}";

                        if (unavailableSlots.Contains(key))
                        {
                            var weightInfo = teacherWeights.ContainsKey(course.TeacherId) ? teacherWeights[course.TeacherId] : (1, false);

                            if (weightInfo.Item2)
                            {
                                hardViolations++;
                            }
                            else
                            {
                                int kisitPuani = 50;
                                if (constraintParams.ContainsKey("G6"))
                                {
                                    try
                                    {
                                        var param = JsonSerializer.Deserialize<Dictionary<string, string>>(constraintParams["G6"]);
                                        if (param.ContainsKey("puan")) kisitPuani = int.Parse(param["puan"]);
                                    }
                                    catch
                                    {
                                        int.TryParse(constraintParams["G6"], out kisitPuani);
                                    }
                                }

                                softCost += (kisitPuani * weightInfo.Item1);
                            }
                        }
                    }
                }
            }

            if (activeConstraints.Contains("HD1") && constraintParams.ContainsKey("HD1"))
            {
                var param = JsonSerializer.Deserialize<Dictionary<string, int>>(constraintParams["HD1"]);
                int maxSaat = param["max_saat"];

                var teacherDailyLoads = solution.Entries
                    .GroupBy(e => new { TeacherId = courses.First(c => c.Id == e.CourseId).TeacherId, e.Day })
                    .Select(g => new { TeacherId = g.Key.TeacherId, Day = g.Key.Day, TotalHours = g.Sum(e => e.Duration) });

                foreach (var load in teacherDailyLoads)
                {
                    if (load.TotalHours > maxSaat)
                        hardViolations++;
                }
            }

            if (activeConstraints.Contains("HD5"))
            {
                foreach (var entry1 in solution.Entries)
                {
                    var course1 = courses.First(c => c.Id == entry1.CourseId);

                    foreach (var entry2 in solution.Entries)
                    {
                        if (entry1 == entry2) continue;
                        var course2 = courses.First(c => c.Id == entry2.CourseId);

                        if (course1.Code == course2.Code &&
                            course1.SubeKodu != course2.SubeKodu &&
                            IsOverlapping(entry1, entry2))
                        {
                            hardViolations++;
                        }
                    }
                }
            }

            if (activeConstraints.Contains("HD7") && constraintParams.ContainsKey("HD7"))
            {
                var param = JsonSerializer.Deserialize<Dictionary<string, int>>(constraintParams["HD7"]);
                int maxSaat = param["max_saat"];

                var studentDailyLoads = solution.Entries
                    .GroupBy(e => new { GroupId = courses.First(c => c.Id == e.CourseId).StudentGroupId, e.Day })
                    .Select(g => new { GroupId = g.Key.GroupId, Day = g.Key.Day, TotalHours = g.Sum(e => e.Duration) });

                foreach (var load in studentDailyLoads)
                {
                    if (load.TotalHours > maxSaat)
                        hardViolations++;
                }
            }

            if (activeConstraints.Contains("HD8"))
            {
                foreach (var entry in solution.Entries)
                {
                    var room = rooms.First(r => r.Id == entry.RoomId);
                    var course = courses.First(c => c.Id == entry.CourseId);

                    if (!course.IsLab && !room.HasProjector)
                    {
                        hardViolations++;
                    }
                }
            }

            hardViolations = hardViolations / 2;

            var studentGroups = courses.Select(c => c.StudentGroupId).Distinct();
            foreach (var groupId in studentGroups)
            {
                for (int day = 1; day <= 5; day++)
                {
                    var groupEntries = solution.Entries
                        .Where(e => courses.First(c => c.Id == e.CourseId).StudentGroupId == groupId && e.Day == day)
                        .OrderBy(e => e.StartHour)
                        .ToList();

                    for (int i = 0; i < groupEntries.Count - 1; i++)
                    {
                        var currentEnd = groupEntries[i].StartHour + groupEntries[i].Duration - 1;
                        var nextStart = groupEntries[i + 1].StartHour;

                        int gap = nextStart - currentEnd - 1;
                        if (gap > 0) softCost += gap;
                    }
                }
            }

            if (activeConstraints.Contains("SD1"))
            {
                var teacherIds = courses.Select(c => c.TeacherId).Distinct();
                foreach (var teacherId in teacherIds)
                {
                    for (int day = 1; day <= 5; day++)
                    {
                        var teacherEntries = solution.Entries
                            .Where(e => courses.First(c => c.Id == e.CourseId).TeacherId == teacherId && e.Day == day)
                            .OrderBy(e => e.StartHour)
                            .ToList();

                        for (int i = 0; i < teacherEntries.Count - 1; i++)
                        {
                            var currentEnd = teacherEntries[i].StartHour + teacherEntries[i].Duration - 1;
                            var nextStart = teacherEntries[i + 1].StartHour;

                            int gap = nextStart - currentEnd - 1;
                            if (gap > 0) softCost += gap;
                        }
                    }
                }
            }

            if (activeConstraints.Contains("SD2"))
            {
                var multiDayCourses = solution.Entries.GroupBy(e => e.CourseId)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.OrderBy(e => e.Day).ToList());

                foreach (var courseEntries in multiDayCourses)
                {
                    for (int i = 0; i < courseEntries.Count - 1; i++)
                    {
                        if (Math.Abs(courseEntries[i].Day - courseEntries[i + 1].Day) == 1)
                        {
                            softCost += 60;
                        }
                    }
                }
            }

            if (activeConstraints.Contains("SD3") && constraintParams.ContainsKey("SD3"))
            {
                var param = JsonSerializer.Deserialize<Dictionary<string, string>>(constraintParams["SD3"]);
                int baslangicSaat = int.Parse(param["baslangic"].Split(':')[0]);
                int engelBaslangic = baslangicSaat - 7;

                foreach (var entry in solution.Entries)
                {
                    for (int i = 0; i < entry.Duration; i++)
                    {
                        if (entry.Day == 5 && (entry.StartHour + i) >= engelBaslangic)
                        {
                            softCost += 40;
                            break;
                        }
                    }
                }
            }

            if (activeConstraints.Contains("SD4"))
            {
                foreach (var entry1 in solution.Entries)
                {
                    var course1 = courses.First(c => c.Id == entry1.CourseId);
                    if (course1.IsCompulsory) continue;

                    foreach (var entry2 in solution.Entries)
                    {
                        if (entry1 == entry2) continue;
                        var course2 = courses.First(c => c.Id == entry2.CourseId);

                        if (!course2.IsCompulsory &&
                            course1.StudentGroupId == course2.StudentGroupId &&
                            IsOverlapping(entry1, entry2))
                        {
                            softCost += 80;
                        }
                    }
                }
            }

            solution.HardViolations = hardViolations;
            solution.SoftCost = softCost;
        }

        private static bool IsOverlapping(ScheduleEntry e1, ScheduleEntry e2)
        {
            if (e1.Day != e2.Day) return false;

            var slots1 = e1.GetOccupiedHours();
            var slots2 = e2.GetOccupiedHours();

            return slots1.Intersect(slots2).Any();
        }
    }
}