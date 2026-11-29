using System;
using System.Collections.Generic;
using System.Linq;
using Ders_Sinav_Programi.Algorithm.Models;
using Ders_Sinav_Programi.Algorithm.Solution;

namespace Ders_Sinav_Programi.Algorithm
{
    public static class InitialSolutionGenerator
    {
        private static Random _random = new Random();

        public static ScheduleSolution Generate(List<Course> courses, List<Room> rooms, List<TimeSlot> timeSlots)
        {
            var solution = new ScheduleSolution();
            var random = new Random();

            // Aynı dersin (şube dahil) aynı saatlere denk gelmemesi için dolu slotları takip edelim.
            // Key: "CourseId-Day-StartHour" -> (Aynı dersin başka bloğu buraya konulmasın)
            var assignedSlots = new HashSet<string>();

            foreach (var course in courses)
            {
                // Dersin tipine uygun derslikleri bul (Lab mı Normal mi?)
                var suitableRooms = rooms.Where(r => r.IsLab == course.IsLab).ToList();
                if (suitableRooms.Count == 0) suitableRooms = rooms;

                // 1. BLOK
                int block1Duration = course.WeeklyHours >= 4 ? 2 : course.WeeklyHours;

                int day1, startHour1;
                bool isValid = false;
                int attempts = 0;

                // Çakışma olmayan bir yer bulana kadar dene
                do
                {
                    var (d, s) = GetRandomValidTimeSlot(timeSlots, block1Duration);
                    day1 = d;
                    startHour1 = s;

                    // Bu saat diliminde aynı derse ait başka bir blok var mı?
                    bool hasConflict = false;
                    for (int i = 0; i < block1Duration; i++)
                    {
                        if (assignedSlots.Contains($"{course.Code}-{day1}-{startHour1 + i}"))
                        {
                            hasConflict = true; break;
                        }
                    }

                    if (!hasConflict) isValid = true;
                    attempts++;
                } while (!isValid && attempts < 100);

                // Yerleştir ve işaretle
                var room1 = suitableRooms[random.Next(suitableRooms.Count)];
                solution.Entries.Add(new ScheduleEntry { CourseId = course.Id, RoomId = room1.Id, Day = day1, StartHour = startHour1, Duration = block1Duration });

                for (int i = 0; i < block1Duration; i++)
                    assignedSlots.Add($"{course.Code}-{day1}-{startHour1 + i}");

                // 2. BLOK (4 saatlikler için)
                if (course.WeeklyHours == 4)
                {
                    int day2, startHour2;
                    isValid = false;
                    attempts = 0;

                    do
                    {
                        var (d, s) = GetRandomValidTimeSlot(timeSlots, 2);
                        day2 = d;
                        startHour2 = s;

                        bool hasConflict = false;
                        // 4 saatlik derslerin 2. bloğu FARKLI bir günde olmalı
                        if (day2 == day1) { hasConflict = true; }
                        else
                        {
                            for (int i = 0; i < 2; i++)
                            {
                                if (assignedSlots.Contains($"{course.Code}-{day2}-{startHour2 + i}"))
                                {
                                    hasConflict = true; break;
                                }
                            }
                        }

                        if (!hasConflict) isValid = true;
                        attempts++;
                    } while (!isValid && attempts < 100);

                    var room2 = suitableRooms[random.Next(suitableRooms.Count)];
                    solution.Entries.Add(new ScheduleEntry { CourseId = course.Id, RoomId = room2.Id, Day = day2, StartHour = startHour2, Duration = 2 });

                    for (int i = 0; i < 2; i++)
                        assignedSlots.Add($"{course.Code}-{day2}-{startHour2 + i}");
                }
            }

            return solution;
        }

        // Rastgele bir gün ve başlangıç saati seçer (gün sonuna taşmayacak şekilde)
        private static (int day, int startHour) GetRandomValidTimeSlot(List<TimeSlot> timeSlots, int duration)
        {
            // 8 saatlik bir günde, 3 saatlik ders en geç 6. saatte başlayabilir (6,7,8)
            // Yani max başlangıç saati = 8 - duration + 1
            int maxStartHour = 8 - duration + 1;

            int randomDay = _random.Next(1, 6); // 1 ile 5 arası
            int randomStartHour = _random.Next(1, maxStartHour + 1);

            return (randomDay, randomStartHour);
        }
    }
}