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
        public static void Evaluate(ScheduleSolution solution, List<Course> courses, List<Room> rooms, List<string> activeConstraints, HashSet<string> unavailableSlots, Dictionary<string, string> constraintParams)
        {
            int hardViolations = 0;
            int softCost = 0;

            // Kural 1: Hoca Çakışması (Eğer G1 aktifse)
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
            }

            // Kural 2: Öğrenci Çakışması (Eğer G3 aktifse)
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

            // Kural 3: Derslik Çakışması (Eğer G2 aktifse)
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
            }

            // Ders bazlı ve tekli kontroller
            foreach (var entry in solution.Entries)
            {
                var course = courses.First(c => c.Id == entry.CourseId);
                var room = rooms.First(r => r.Id == entry.RoomId);

                // G4: Kapasite Yeterliliği
                if (activeConstraints.Contains("G4") && room.Capacity < course.StudentCount)
                    hardViolations++;

                // G5: Derslik Türü Uygunluğu (Lab/Normal)
                if (activeConstraints.Contains("G5") && course.IsLab != room.IsLab)
                    hardViolations++;

                // G7: Öğle Arası Koruması (Saat 12:00-13:00 arasına denk geliyorsa)
                if (activeConstraints.Contains("G7") && constraintParams.ContainsKey("G7"))
                {
                    var param = JsonSerializer.Deserialize<Dictionary<string, string>>(constraintParams["G7"]);
                    string baslangic = param["baslangic"]; // Örn: "12:00"
                    string bitis = param["bitis"];         // Örn: "13:00"

                    // Saatleri int'e çevirelim (12:00 -> 12)
                    int baslangicSaat = int.Parse(baslangic.Split(':')[0]);
                    int bitisSaat = int.Parse(bitis.Split(':')[0]);

                    // Zaman dilimi mantığı: 1. saat 08:00-09:00, 2. saat 09:00-10:00, ...
                    // 12:00 -> 5. saat (08,09,10,11,12) -> Zaman_dilimi_id = 5
                    // 13:00 -> 6. saat -> Zaman_dilimi_id = 6
                    int engelBaslangic = baslangicSaat - 7; // 12:00 -> 5
                    int engelBitis = bitisSaat - 7;         // 13:00 -> 6

                    // Dersin işgal ettiği tüm saatler
                    for (int i = 0; i < entry.Duration; i++)
                    {
                        int currentHour = entry.StartHour + i;
                        if (currentHour >= engelBaslangic && currentHour < engelBitis)
                        {
                            hardViolations++;
                        }
                    }
                }

                // G6: Hoca Müsaitlik Kısıtı
                if (activeConstraints.Contains("G6"))
                {
                    for (int i = 0; i < entry.Duration; i++)
                    {
                        int currentHour = entry.StartHour + i;
                        string key = $"{course.TeacherId}-{entry.Day}-{currentHour}";
                        if (unavailableSlots.Contains(key))
                        {
                            hardViolations++;
                        }
                    }
                }
            }

            // HD1: Hoca Günlük Max Ders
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

            // HD5: Şube Çakışmazlığı (Aynı dersin farklı şubeleri aynı anda olamaz)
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

            // HD8: Özel Ekipman Zorunluluğu (Projeksiyon)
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

            // 2. SOFT KISITLAR (Yumuşak Maliyetler)

            // Kural 5: Öğrenci Boşlukları (S_1)
            // Bir sınıfın gün içinde dersleri arasında boşluk varsa ceza.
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

            // Kural 6: SD1 - Hoca Boşlukları (İki Ders Arası Boşluk)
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
                            if (gap > 0) softCost += gap; // Her boşluk saati kadar ceza
                        }
                    }
                }
            }

            // Kural 8: SD2 - Ders Sürekliliği/Dağılımı
            // Haftada birden fazla olan dersler ardışık günlere değil, dağıtılmalıdır.
            if (activeConstraints.Contains("SD2"))
            {
                var multiDayCourses = solution.Entries.GroupBy(e => e.CourseId)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.OrderBy(e => e.Day).ToList());

                foreach (var courseEntries in multiDayCourses)
                {
                    for (int i = 0; i < courseEntries.Count - 1; i++)
                    {
                        // Eğer iki blok arasında sadece 1 gün varsa (ör: Pazartesi ve Salı ise) ceza ver
                        if (Math.Abs(courseEntries[i].Day - courseEntries[i + 1].Day) == 1)
                        {
                            softCost += 60; // SD2 varsayılan ceza puanı
                        }
                    }
                }
            }

            // Kural 9: SD3 - Cuma Öğleden Sonra Boş
            // Kural 9: SD3 - Cuma Öğleden Sonra Boş
            if (activeConstraints.Contains("SD3") && constraintParams.ContainsKey("SD3"))
            {
                var param = JsonSerializer.Deserialize<Dictionary<string, string>>(constraintParams["SD3"]);
                int baslangicSaat = int.Parse(param["baslangic"].Split(':')[0]);
                int engelBaslangic = baslangicSaat - 7; // 15:00 -> 8. saat

                // EKSİK OLAN KISIM: Tüm ders atamalarını dönüyoruz
                foreach (var entry in solution.Entries)
                {
                    for (int i = 0; i < entry.Duration; i++)
                    {
                        if (entry.Day == 5 && (entry.StartHour + i) >= engelBaslangic)
                        {
                            softCost += 40; // SD3 varsayılan ceza puanı
                            break; // Aynı ders için 2 kere ceza yazmasın
                        }
                    }
                }
            }

            // Kural 10: SD4 - Seçmeli Çakışması (Aynı sınıfın seçmeli derslerinin çakışması)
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
                            softCost += 80; // SD4 varsayılan ceza puanı
                        }
                    }
                }
            }

            solution.HardViolations = hardViolations;
            solution.SoftCost = softCost;
        }

        // İki dersin zaman olarak çakışıp çakışmadığını kontrol eder
        private static bool IsOverlapping(ScheduleEntry e1, ScheduleEntry e2)
        {
            if (e1.Day != e2.Day) return false;

            var slots1 = e1.GetOccupiedHours();
            var slots2 = e2.GetOccupiedHours();

            return slots1.Intersect(slots2).Any();
        }
    }
}