using System;
using System.Collections.Generic;
using System.Linq;
using Ders_Sinav_Programi.Algorithm;
using Ders_Sinav_Programi.Algorithm.Models;
using Ders_Sinav_Programi.Algorithm.Solution;
using Ders_Sinav_Programi.Models;

namespace Ders_Sinav_Programi.Services
{
    public class AlgorithmService
    {
        public ScheduleSolution GenerateSchedule(int bolumId, int akademikDonemId)
        {
            var courses = AlgorithmDatabaseService.GetCoursesFromDb(bolumId, akademikDonemId);
            var rooms = AlgorithmDatabaseService.GetRoomsFromDb(bolumId);
            var timeSlots = GetTimeSlots();

            var activeConstraints = AlgorithmDatabaseService.GetActiveConstraintsFromDb(bolumId);
            var unavailableSlots = AlgorithmDatabaseService.GetTeacherUnavailabilityFromDb();
            var constraintParams = AlgorithmDatabaseService.GetConstraintParametersFromDb(bolumId);
            var teacherWeights = AlgorithmDatabaseService.GetTeacherWeightsFromDb();
            var externalOccupied = AlgorithmDatabaseService.GetOccupiedResourcesFromOtherDepartments(bolumId, akademikDonemId);

            Console.WriteLine("Algoritmanın Gördüğü Kısıtlar: " + string.Join(", ", activeConstraints));

            var mbo = new MboSolver
            {
                PopulationSize = 10,
                NeighborsPerBird = 5,
                SharedNeighbors = 2,
                MaxTours = 2000,
                InitialTemperature = 50.0,
                CoolingRate = 0.99
            };

            var finalSolution = mbo.Solve(courses, rooms, timeSlots, activeConstraints, unavailableSlots, constraintParams, teacherWeights, externalOccupied);

            if (finalSolution.HardViolations == 0)
            {
                AlgorithmDatabaseService.SaveScheduleToDb(finalSolution, courses, akademikDonemId, bolumId);
            }

            return finalSolution;
        }

        private List<TimeSlot> GetTimeSlots()
        {
            var slots = new List<TimeSlot>();
            int id = 1;
            for (int day = 1; day <= 5; day++)
            {
                for (int hour = 1; hour <= 8; hour++)
                {
                    slots.Add(new TimeSlot { Id = id, Day = day, Hour = hour });
                    id++;
                }
            }
            return slots;
        }

        public List<DersProgramiGorunumModel> GetScheduleFromDb(int bolumId, int donemId, int sinifDuzeyiId)
{
            var result = new List<DersProgramiGorunumModel>();

            using (Microsoft.Data.SqlClient.SqlConnection conn = new Microsoft.Data.SqlClient.SqlConnection(
                "Server=localhost\\SQLEXPRESS;Database=dersprogrami;Trusted_Connection=True;TrustServerCertificate=True;"))
            {
                conn.Open();

                string sinifFiltresi = sinifDuzeyiId > 0 ? " AND d.Sinif_duzeyi_id = @SinifDuzeyiId" : "";

                string query = $@"
            SELECT dp.Ders_programi_id, dp.Gun, dp.Zaman_dilimi_id, dp.Sinif_id,
                   d.Ders_id, d.Ders_kodu, d.Ders_adi, d.Sinif_duzeyi_id,
                   st.Sinif_tipi_adi, s.Blok, s.Kat,
                   k.Email AS HocaEmail
            FROM Ders_Programi dp
            INNER JOIN Ders d ON dp.Ders_id = d.Ders_id
            INNER JOIN Sinif s ON dp.Sinif_id = s.Sinif_id
            LEFT JOIN Sinif_Tipi st ON s.Sinif_tipi_id = st.Sinif_tipi_id
            LEFT JOIN Kullanici k ON dp.Kullanici_id = k.Kullanici_id
            WHERE d.Bolum_id = @BolumId AND dp.Akademik_donem_id = @DonemId
            {sinifFiltresi}";

                using (Microsoft.Data.SqlClient.SqlCommand cmd = new Microsoft.Data.SqlClient.SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@BolumId", bolumId);
                    cmd.Parameters.AddWithValue("@DonemId", donemId);
                    if (sinifDuzeyiId > 0)
                        cmd.Parameters.AddWithValue("@SinifDuzeyiId", sinifDuzeyiId);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new DersProgramiGorunumModel
                            {
                                DersProgramiId = Convert.ToInt32(reader["Ders_programi_id"]),
                                DersId = Convert.ToInt32(reader["Ders_id"]),
                                SinifId = Convert.ToInt32(reader["Sinif_id"]),
                                Gun = Convert.ToInt32(reader["Gun"]),
                                Saat = Convert.ToInt32(reader["Zaman_dilimi_id"]),
                                DersKodu = reader["Ders_kodu"].ToString(),
                                DersAdi = reader["Ders_adi"].ToString(),
                                SinifAdi = $"{reader["Blok"]} - {reader["Kat"]} ({reader["Sinif_tipi_adi"]})",
                                HocaAdi = reader["HocaEmail"]?.ToString() ?? "Atanmadı",
                                SinifDuzeyiId = Convert.ToInt32(reader["Sinif_duzeyi_id"])
                            });
                        }
                    }
                }
            }
            return result;
        }

        public ExamSolution GenerateExamSchedule(int bolumId, int sinavTipiId, int akademikDonemId)
        {
            var exams = AlgorithmDatabaseService.GetExamsFromDb(bolumId, sinavTipiId, akademikDonemId);
            if (exams.Count == 0) return new ExamSolution();

            var rooms = AlgorithmDatabaseService.GetExamRoomsFromDb(bolumId);
            var gozetmenler = AlgorithmDatabaseService.GetGozetmenHavuzuFromDb();
            var activeConstraints = AlgorithmDatabaseService.GetActiveConstraintsFromDb(bolumId);
            var externalOccupied = AlgorithmDatabaseService.GetOccupiedExamResourcesFromOtherDepartments(bolumId, akademikDonemId);

            var (startDate, endDate) = AlgorithmDatabaseService.GetExamDateRange(sinavTipiId);

            var solver = new ExamSolver
            {
                PopulationSize = 10,
                NeighborsPerBird = 5,
                SharedNeighbors = 2,
                MaxTours = 2000,
                InitialTemperature = 50.0,
                CoolingRate = 0.99
            };

            var finalSolution = solver.Solve(exams, rooms, gozetmenler, startDate, endDate, activeConstraints, externalOccupied, sinavTipiId);

            if (finalSolution.HardViolations == 0)
            {
                AlgorithmDatabaseService.SaveExamScheduleToDb(finalSolution, exams, akademikDonemId, bolumId, sinavTipiId);
            }

            return finalSolution;
        }

        public List<ExamScheduleViewModel> GetExamScheduleFromDb(int bolumId, int sinavTipiId, int donemId)
        {
            var result = new List<ExamScheduleViewModel>();

            using (var conn = new Microsoft.Data.SqlClient.SqlConnection(
                "Server=localhost\\SQLEXPRESS;Database=dersprogrami;Trusted_Connection=True;TrustServerCertificate=True;"))
            {
                conn.Open();
                string query = @"
            SELECT sp.Sinav_programi_id, sp.Sinav_tarihi, sp.Baslangic_saati, sp.Bitis_saati,
                   d.Ders_adi, s.Sinav_suresi, s.Sinav_Ogrenci_Sayisi,
                   sn.Sinif_id, st.Sinif_tipi_adi, sn.Blok, sn.Kat, sn.Kapasite
            FROM Sinav_Programi sp
            INNER JOIN Sinav s ON sp.Sinav_id = s.Sinav_id
            INNER JOIN Ders d ON s.Ders_id = d.Ders_id
            INNER JOIN Sinif sn ON sp.Sinif_id = sn.Sinif_id
            LEFT JOIN Sinif_Tipi st ON sn.Sinif_tipi_id = st.Sinif_tipi_id
            WHERE d.Bolum_id = @BolumId AND s.Sinav_tipi_id = @SinavTipiId AND sp.Akademik_donem_id = @DonemId
            ORDER BY sp.Sinav_tarihi, sp.Baslangic_saati";

                using (var cmd = new Microsoft.Data.SqlClient.SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@BolumId", bolumId);
                    cmd.Parameters.AddWithValue("@SinavTipiId", sinavTipiId);
                    cmd.Parameters.AddWithValue("@DonemId", donemId);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var spId = Convert.ToInt32(reader["Sinav_programi_id"]);
                            var viewModel = new ExamScheduleViewModel
                            {
                                SinavProgramiId = spId,
                                SinavTarihi = Convert.ToDateTime(reader["Sinav_tarihi"]),
                                BaslangicSaati = (TimeSpan)reader["Baslangic_saati"],
                                BitisSaati = (TimeSpan)reader["Bitis_saati"],
                                DersAdi = reader["Ders_adi"].ToString(),
                                Sure = Convert.ToInt32(reader["Sinav_suresi"]),
                                OgrenciSayisi = reader["Sinav_Ogrenci_Sayisi"] != DBNull.Value
                                    ? Convert.ToInt32(reader["Sinav_Ogrenci_Sayisi"]) : 0,
                                SinifAdi = $"{reader["Blok"]} - {reader["Kat"]} ({reader["Sinif_tipi_adi"]})",
                                Kapasite = Convert.ToInt32(reader["Kapasite"]),
                                Gozetmenler = new List<string>()
                            };

                            using (var gConn = new Microsoft.Data.SqlClient.SqlConnection(
                                "Server=localhost\\SQLEXPRESS;Database=dersprogrami;Trusted_Connection=True;TrustServerCertificate=True;"))
                            {
                                gConn.Open();
                                var gCmd = new Microsoft.Data.SqlClient.SqlCommand(
                                    "SELECT k.Email FROM Sinav_Gozetmen sg INNER JOIN Kullanici k ON sg.Kullanici_id = k.Kullanici_id WHERE sg.Sinav_programi_id = @spId", gConn);
                                gCmd.Parameters.AddWithValue("@spId", spId);
                                using (var gReader = gCmd.ExecuteReader())
                                {
                                    while (gReader.Read())
                                        viewModel.Gozetmenler.Add(gReader["Email"].ToString());
                                }
                            }

                            result.Add(viewModel);
                        }
                    }
                }
            }
            return result;
        }
    }
}