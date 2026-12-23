using System;
using System.Collections.Generic;
using System.Linq;
using Ders_Sinav_Programi.Algorithm.Models;
using Ders_Sinav_Programi.Algorithm.Solution;

namespace Ders_Sinav_Programi.Algorithm.Fitness
{
    public static class ExamFitnessCalculator
    {
        public static void Evaluate(
            ExamSolution solution,
            List<Exam> exams,
            List<Room> rooms,
            List<Gozetmen> gozetmenler,
            List<string> activeConstraints,
            List<OccupiedExamResource> externalOccupied,
            int sinavTipiId)
        {
            int hardViolations = 0;
            int softCost = 0;

            // HS1: Gözetmen Çakışması
            if (activeConstraints.Contains("HS1"))
            {
                foreach (var entry in solution.Entries)
                {
                    if (entry.Gozetmen1Id == entry.Gozetmen2Id)
                        hardViolations += 2;
                }
                foreach (var entry1 in solution.Entries)
                {
                    foreach (var entry2 in solution.Entries)
                    {
                        if (entry1 == entry2) continue;
                        if (IsOverlapping(entry1, entry2))
                        {
                            if (entry1.Gozetmen1Id == entry2.Gozetmen1Id ||
                                entry1.Gozetmen1Id == entry2.Gozetmen2Id ||
                                entry1.Gozetmen2Id == entry2.Gozetmen1Id ||
                                entry1.Gozetmen2Id == entry2.Gozetmen2Id)
                            {
                                hardViolations++;
                            }
                        }
                    }
                }
            }

            // HS8: Sınav Derslik Kapasitesi + Lab Uyumu
            if (activeConstraints.Contains("HS8"))
            {
                foreach (var entry in solution.Entries)
                {
                    var exam = exams.First(e => e.Id == entry.ExamId);
                    var room = rooms.First(r => r.Id == entry.RoomId);

                    // Kapasite kontrolü
                    if (room.Capacity < exam.StudentCount)
                        hardViolations++;

                    // Lab dersleri için lab dersliği zorunlu
                    if (exam.IsLab && !room.IsLab)
                        hardViolations++;
                }
            }

            // HS5: Günde Max Sınav Sayısı (öğrenci grubu)
            if (activeConstraints.Contains("HS5"))
            {
                var studentGroups = exams.Select(e => e.SinifDuzeyiId).Distinct();
                foreach (var groupId in studentGroups)
                {
                    var groupExams = exams.Where(e => e.SinifDuzeyiId == groupId).Select(e => e.Id).ToList();
                    var groupEntries = solution.Entries.Where(e => groupExams.Contains(e.ExamId)).ToList();
                    var dailyCounts = groupEntries.GroupBy(e => e.ExamDate.Date);
                    foreach (var dayGroup in dailyCounts)
                    {
                        if (dayGroup.Count() > 2)
                            hardViolations++;
                    }
                }
            }

            // HS6: Sınavlar Arası Minimum Süre (aynı öğrenci grubu)
            if (activeConstraints.Contains("HS6"))
            {
                var studentGroups = exams.Select(e => e.SinifDuzeyiId).Distinct();
                foreach (var groupId in studentGroups)
                {
                    var groupExams = exams.Where(e => e.SinifDuzeyiId == groupId).Select(e => e.Id).ToList();
                    var groupEntries = solution.Entries.Where(e => groupExams.Contains(e.ExamId))
                        .OrderBy(e => e.ExamDate).ThenBy(e => e.StartTime).ToList();

                    for (int i = 0; i < groupEntries.Count - 1; i++)
                    {
                        var current = groupEntries[i];
                        var next = groupEntries[i + 1];
                        var gap = (next.ExamDate + next.StartTime) - (current.ExamDate + current.EndTime);
                        if (gap.TotalHours < 24) // Minimum 24 saat ara
                            hardViolations++;
                    }
                }
            }

            // HS7: Gözetmen Günlük Max Sınav (soft)
            if (activeConstraints.Contains("HS7"))
            {
                var allGozetmen = solution.Entries.SelectMany(e => new[] { e.Gozetmen1Id, e.Gozetmen2Id }).Distinct();
                foreach (var gId in allGozetmen)
                {
                    var gEntries = solution.Entries.Where(e => e.Gozetmen1Id == gId || e.Gozetmen2Id == gId).ToList();
                    var dailyCounts = gEntries.GroupBy(e => e.ExamDate.Date);
                    foreach (var dayGroup in dailyCounts)
                    {
                        if (dayGroup.Count() > 2)
                            softCost += (dayGroup.Count() - 2) * 100;
                    }
                }
            }

            // HS9: Sabah/Öğleden Sonra Dengesi (soft)
            if (activeConstraints.Contains("HS9"))
            {
                var studentGroups = exams.Select(e => e.SinifDuzeyiId).Distinct();
                foreach (var groupId in studentGroups)
                {
                    var groupExams = exams.Where(e => e.SinifDuzeyiId == groupId).Select(e => e.Id).ToList();
                    var groupEntries = solution.Entries.Where(e => groupExams.Contains(e.ExamId)).ToList();
                    var dailyGroups = groupEntries.GroupBy(e => e.ExamDate.Date);
                    foreach (var dayGroup in dailyGroups)
                    {
                        if (dayGroup.Count() == 2)
                        {
                            var sabah = dayGroup.Any(e => e.StartTime.Hours < 12);
                            var ogledenSonra = dayGroup.Any(e => e.StartTime.Hours >= 12);
                            if (!(sabah && ogledenSonra))
                                softCost += 40;
                        }
                    }
                }
            }

            // HS3: Ortak Sınav Zamanı (aynı dersin şubeleri aynı saatte)
            // Not: Bu kısıt için derslerin "ortak sınav" bilgisi gerekiyor, şimdilik atlıyoruz.

            // HS4: Sınav Süresi Çakışması
            if (activeConstraints.Contains("HS4"))
            {
                foreach (var entry1 in solution.Entries)
                {
                    foreach (var entry2 in solution.Entries)
                    {
                        if (entry1 == entry2) continue;
                        if (IsOverlapping(entry1, entry2) && entry1.Duration != entry2.Duration)
                            hardViolations++;
                    }
                }
            }

            foreach (var entry in solution.Entries)
            {
                foreach (var ext in externalOccupied)
                {
                    if (ext.RoomId == entry.RoomId && IsSameTime(entry, ext))
                        hardViolations += 2;

                    if (ext.GozetmenId.HasValue &&
                        (ext.GozetmenId.Value == entry.Gozetmen1Id || ext.GozetmenId.Value == entry.Gozetmen2Id) &&
                        IsSameTime(entry, ext))
                        hardViolations += 2;
                }
            }

            hardViolations = hardViolations / 2;
            solution.HardViolations = hardViolations;
            solution.SoftCost = softCost;
        }

        private static bool IsOverlapping(ExamEntry e1, ExamEntry e2)
        {
            if (e1.ExamDate.Date != e2.ExamDate.Date) return false;
            return e1.StartTime < e2.EndTime && e2.StartTime < e1.EndTime;
        }

        private static bool IsSameTime(ExamEntry entry, OccupiedExamResource ext)
        {
            if (entry.ExamDate.Date != ext.Date.Date) return false;
            return entry.StartTime < ext.EndTime && ext.StartTime < entry.EndTime;
        }
    }
}