using Ders_Sinav_Programi.Algorithm.Models;
using Ders_Sinav_Programi.Algorithm.Solution;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;

namespace Ders_Sinav_Programi.Services
{
    public static class AlgorithmDatabaseService
    {
        
        private static readonly string ConnectionString =
            "Server=localhost\\SQLEXPRESS;Database=dersprogrami;Trusted_Connection=True;TrustServerCertificate=True;";

        
        public static List<Course> GetCoursesFromDb(int bolumId, int akademikDonemId)
        {
            var courses = new List<Course>();

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                string query = @"
            SELECT 
                d.Ders_id, 
                d.Ders_kodu, 
                d.Ders_adi, 
                d.Haftalik_saat, 
                d.Ogrenci_sayisi, 
                d.Sinif_duzeyi_id,
                d.Sube_kodu,
                dou.Kullanici_id AS TeacherId,
                st.Sinif_tipi_adi
            FROM Ders d
            LEFT JOIN Ders_Ogretim_Uyesi dou ON d.Ders_id = dou.Ders_id
            LEFT JOIN Sinif_Tipi st ON d.Ders_tipi_id = st.Sinif_tipi_id
            WHERE d.Bolum_id = @BolumId AND d.Akademik_donem_id = @DonemId";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@BolumId", bolumId);
                    cmd.Parameters.AddWithValue("@DonemId", akademikDonemId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string sinifTipi = reader["Sinif_tipi_adi"]?.ToString() ?? "";
                            bool isLab = sinifTipi.Contains("Laboratuvar");

                            var course = new Course
                            {
                                Id = Convert.ToInt32(reader["Ders_id"]),
                                Code = reader["Ders_kodu"].ToString(),
                                Name = reader["Ders_adi"].ToString(),
                                WeeklyHours = Convert.ToInt32(reader["Haftalik_saat"]),
                                StudentCount = reader["Ogrenci_sayisi"] != DBNull.Value ? Convert.ToInt32(reader["Ogrenci_sayisi"]) : 30,
                                StudentGroupId = Convert.ToInt32(reader["Sinif_duzeyi_id"]),
                                TeacherId = reader["TeacherId"] != DBNull.Value ? Convert.ToInt32(reader["TeacherId"]) : 1,
                                IsLab = isLab,
                                IsCompulsory = true,

                                SubeKodu = reader["Sube_kodu"] != DBNull.Value ? reader["Sube_kodu"].ToString() : "A"
                            };
                            courses.Add(course);
                        }
                    }
                }
            }
            return courses;
        }

        public static List<Room> GetRoomsFromDb(int bolumId)
        {
            var rooms = new List<Room>();

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string query = @"
            SELECT s.Sinif_id, s.Kapasite, st.Sinif_tipi_adi, s.Blok, s.Kat,
                   s.Projeksiyon_var_mi, s.Bilgisayar_var_mi
            FROM Sinif s
            LEFT JOIN Sinif_Tipi st ON s.Sinif_tipi_id = st.Sinif_tipi_id
            WHERE s.Kullanim_Kapsami = 'Fakulte' 
               OR (s.Kullanim_Kapsami = 'Bolum' AND s.Bolum_id = @BolumId)
               OR s.Kullanim_Kapsami = 'Ortak'";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@BolumId", bolumId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string sinifTipi = reader["Sinif_tipi_adi"]?.ToString() ?? "";
                            bool isLab = sinifTipi.Contains("Laboratuvar");

                            var room = new Room
                            {
                                Id = Convert.ToInt32(reader["Sinif_id"]),
                                Name = $"{reader["Blok"]}-{reader["Kat"]}-{reader["Sinif_id"]}",
                                Capacity = Convert.ToInt32(reader["Kapasite"]),
                                IsLab = isLab,
                                HasProjector = reader["Projeksiyon_var_mi"] != DBNull.Value && Convert.ToBoolean(reader["Projeksiyon_var_mi"]),
                                HasComputer = reader["Bilgisayar_var_mi"] != DBNull.Value && Convert.ToBoolean(reader["Bilgisayar_var_mi"])
                            };
                            rooms.Add(room);
                        }
                    }
                }
            }
            return rooms;
        }

        public static void SaveScheduleToDb(ScheduleSolution solution, List<Course> courses, int akademikDonemId, int bolumId)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                string deleteQuery = "DELETE FROM Ders_Programi WHERE Akademik_donem_id = @DonemId AND Bolum_id = @BolumId";
                using (SqlCommand deleteCmd = new SqlCommand(deleteQuery, conn))
                {
                    deleteCmd.Parameters.AddWithValue("@DonemId", akademikDonemId);
                    deleteCmd.Parameters.AddWithValue("@BolumId", bolumId);
                    deleteCmd.ExecuteNonQuery();
                }

                string insertQuery = @"
            INSERT INTO Ders_Programi (Ders_id, Kullanici_id, Sinif_id, Gun, Zaman_dilimi_id, Akademik_donem_id, Bolum_id)
            VALUES (@DersId, @KullaniciId, @SinifId, @Gun, @ZamanDilimiId, @DonemId, @BolumId)";

                foreach (var entry in solution.Entries)
                {
                    var course = courses.First(c => c.Id == entry.CourseId);

                    for (int i = 0; i < entry.Duration; i++)
                    {
                        using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                        {
                            insertCmd.Parameters.AddWithValue("@DersId", entry.CourseId);
                            insertCmd.Parameters.AddWithValue("@KullaniciId", course.TeacherId);
                            insertCmd.Parameters.AddWithValue("@SinifId", entry.RoomId);
                            insertCmd.Parameters.AddWithValue("@Gun", entry.Day);
                            insertCmd.Parameters.AddWithValue("@ZamanDilimiId", entry.StartHour + i);
                            insertCmd.Parameters.AddWithValue("@DonemId", akademikDonemId);
                            insertCmd.Parameters.AddWithValue("@BolumId", bolumId);
                            insertCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        public static List<string> GetActiveConstraintsFromDb(int bolumId)
        {
            var activeConstraintCodes = new List<string>();

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                string query = @"
                    SELECT k.Kisit_Kodu 
                    FROM Bolum_Kisitlari bk
                    INNER JOIN Kisit_Katalogu k ON bk.Kisit_id = k.Kisit_id
                    WHERE bk.Bolum_id = @BolumId AND bk.Aktif_mi = 1";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@BolumId", bolumId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            activeConstraintCodes.Add(reader["Kisit_Kodu"].ToString());
                        }
                    }
                }
            }
            return activeConstraintCodes;
        }


        public static HashSet<string> GetTeacherUnavailabilityFromDb()
        {
            var unavailableSlots = new HashSet<string>();

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string query = "SELECT Kullanici_id, Gun, Zaman_dilimi_id FROM Musaitlik";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int teacherId = Convert.ToInt32(reader["Kullanici_id"]);
                        string gunMetni = reader["Gun"].ToString();
                        int hour = Convert.ToInt32(reader["Zaman_dilimi_id"]);

                        int day = 1;
                        switch (gunMetni)
                        {
                            case "Pazartesi": day = 1; break;
                            case "Salı": day = 2; break;
                            case "Çarşamba": day = 3; break;
                            case "Perşembe": day = 4; break;
                            case "Cuma": day = 5; break;
                            default:
                                int.TryParse(gunMetni, out day);
                                break;
                        }

                        unavailableSlots.Add($"{teacherId}-{day}-{hour}");
                    }
                }
            }
            return unavailableSlots;
        }

        public static Dictionary<string, string> GetConstraintParametersFromDb(int bolumId)
        {
            var parameters = new Dictionary<string, string>();
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string query = @"
                    SELECT k.Kisit_Kodu, bk.Parametre_Degeri 
                    FROM Bolum_Kisitlari bk
                    INNER JOIN Kisit_Katalogu k ON bk.Kisit_id = k.Kisit_id
                    WHERE bk.Bolum_id = @BolumId AND bk.Aktif_mi = 1 AND bk.Parametre_Degeri IS NOT NULL";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@BolumId", bolumId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            parameters[reader["Kisit_Kodu"].ToString()] = reader["Parametre_Degeri"].ToString();
                        }
                    }
                }
            }
            return parameters;
        }

        public static Dictionary<int, (int Agirlik, bool Hard)> GetTeacherWeightsFromDb()
        {
            var weights = new Dictionary<int, (int, bool)>();

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                string query = @"
                    SELECT k.Kullanici_id, 
                           ISNULL(u.Agirlik, 1) AS Agirlik, 
                           CASE WHEN k.Rol_id IN (1, 3) THEN 1 ELSE 0 END AS IsHard
                    FROM Kullanici k
                    LEFT JOIN Unvan u ON k.Unvan_id = u.Unvan_id
                    WHERE k.Rol_id IN (1, 2, 3, 4)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int teacherId = Convert.ToInt32(reader["Kullanici_id"]);
                        int agirlik = Convert.ToInt32(reader["Agirlik"]);
                        bool isHard = Convert.ToInt32(reader["IsHard"]) == 1;

                        weights[teacherId] = (agirlik, isHard);
                    }
                }
            }
            return weights;
        }

        public static List<OccupiedResource> GetOccupiedResourcesFromOtherDepartments(int bolumId, int akademikDonemId)
        {
            var occupied = new List<OccupiedResource>();

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string query = @"
            SELECT dp.Kullanici_id, dp.Sinif_id, dp.Gun, dp.Zaman_dilimi_id
            FROM Ders_Programi dp
            WHERE dp.Akademik_donem_id = @DonemId AND dp.Bolum_id IS NOT NULL AND dp.Bolum_id != @BolumId";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@DonemId", akademikDonemId);
                    cmd.Parameters.AddWithValue("@BolumId", bolumId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            occupied.Add(new OccupiedResource
                            {
                                TeacherId = reader["Kullanici_id"] != DBNull.Value ? Convert.ToInt32(reader["Kullanici_id"]) : 0,
                                RoomId = Convert.ToInt32(reader["Sinif_id"]),
                                Day = Convert.ToInt32(reader["Gun"]),
                                Hour = Convert.ToInt32(reader["Zaman_dilimi_id"])
                            });
                        }
                    }
                }
            }
            return occupied;
        }

        public static List<Exam> GetExamsFromDb(int bolumId, int sinavTipiId, int akademikDonemId)
        {
            var exams = new List<Exam>();
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string query = @"
            SELECT s.Sinav_id, s.Ders_id, s.Sinav_suresi, s.Sinav_Ogrenci_Sayisi,
                   d.Ders_adi, d.Bolum_id, d.Sinif_duzeyi_id, d.Ogrenci_sayisi AS DersOgrenciSayisi,
                   d.Ders_tipi_id
            FROM Sinav s
            INNER JOIN Ders d ON s.Ders_id = d.Ders_id
            WHERE d.Bolum_id = @BolumId AND s.Sinav_tipi_id = @SinavTipiId AND s.Akademik_donem_id = @DonemId";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@BolumId", bolumId);
                    cmd.Parameters.AddWithValue("@SinavTipiId", sinavTipiId);
                    cmd.Parameters.AddWithValue("@DonemId", akademikDonemId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            exams.Add(new Exam
                            {
                                Id = Convert.ToInt32(reader["Sinav_id"]),
                                CourseId = Convert.ToInt32(reader["Ders_id"]),
                                Duration = Convert.ToInt32(reader["Sinav_suresi"]),
                                StudentCount = reader["Sinav_Ogrenci_Sayisi"] != DBNull.Value
                                    ? Convert.ToInt32(reader["Sinav_Ogrenci_Sayisi"])
                                    : Convert.ToInt32(reader["DersOgrenciSayisi"]),
                                CourseName = reader["Ders_adi"].ToString(),
                                BolumId = Convert.ToInt32(reader["Bolum_id"]),
                                SinifDuzeyiId = Convert.ToInt32(reader["Sinif_duzeyi_id"]),
                                IsLab = reader["Ders_tipi_id"] != DBNull.Value && Convert.ToInt32(reader["Ders_tipi_id"]) == 2
                            });
                        }
                    }
                }
            }
            return exams;
        }

        // 2. Sınav için uygun derslikleri çek
        public static List<Room> GetExamRoomsFromDb(int bolumId)
        {
            var rooms = new List<Room>();
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string query = @"
                    SELECT s.Sinif_id, s.Kapasite, st.Sinif_tipi_adi, s.Blok, s.Kat,
                           s.Projeksiyon_var_mi, s.Bilgisayar_var_mi
                    FROM Sinif s
                    LEFT JOIN Sinif_Tipi st ON s.Sinif_tipi_id = st.Sinif_tipi_id
                    WHERE (s.Kullanim_Turu IN ('Sinav', 'HerIkisi') OR s.Kullanim_Turu IS NULL)
                      AND (s.Kullanim_Kapsami = 'Fakulte' 
                           OR s.Kullanim_Kapsami = 'Ortak'
                           OR (s.Kullanim_Kapsami = 'Bolum' AND s.Bolum_id = @BolumId))";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@BolumId", bolumId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string sinifTipi = reader["Sinif_tipi_adi"]?.ToString() ?? "";
                            bool isLab = sinifTipi.Contains("Laboratuvar");

                            rooms.Add(new Room
                            {
                                Id = Convert.ToInt32(reader["Sinif_id"]),
                                Name = $"{reader["Blok"]}-{reader["Kat"]}-{reader["Sinif_id"]}",
                                Capacity = Convert.ToInt32(reader["Kapasite"]),
                                IsLab = isLab,
                                HasProjector = reader["Projeksiyon_var_mi"] != DBNull.Value && Convert.ToBoolean(reader["Projeksiyon_var_mi"]),
                                HasComputer = reader["Bilgisayar_var_mi"] != DBNull.Value && Convert.ToBoolean(reader["Bilgisayar_var_mi"])
                            });
                        }
                    }
                }
            }
            return rooms;
        }

        // 3. Gözetmen havuzunu çek (Unvan.Gozetmen_Olabilir_Mi = 1 olanlar)
        public static List<Gozetmen> GetGozetmenHavuzuFromDb()
        {
            var gozetmenler = new List<Gozetmen>();
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string query = @"
            SELECT k.Kullanici_id, k.Email, u.Unvan_adi, u.Agirlik
            FROM Kullanici k
            INNER JOIN Unvan u ON k.Unvan_id = u.Unvan_id
            WHERE u.Gozetmen_Olabilir_Mi = 1 AND k.Aktif_mi = 1";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        gozetmenler.Add(new Gozetmen
                        {
                            Id = Convert.ToInt32(reader["Kullanici_id"]),
                            Email = reader["Email"].ToString(),
                            Unvan = reader["Unvan_adi"].ToString(),
                            Agirlik = Convert.ToInt32(reader["Agirlik"])
                        });
                    }
                }
            }
            return gozetmenler;
        }

        // 4. Diğer bölümlerin dolu sınav kaynaklarını çek (gözetmen + derslik)
        public static List<OccupiedExamResource> GetOccupiedExamResourcesFromOtherDepartments(int bolumId, int akademikDonemId)
        {
            var occupied = new List<OccupiedExamResource>();
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string query = @"
            SELECT sp.Sinif_id, sp.Sinav_tarihi, sp.Baslangic_saati, sp.Bitis_saati, sg.Kullanici_id
            FROM Sinav_Programi sp
            INNER JOIN Sinav s ON sp.Sinav_id = s.Sinav_id
            INNER JOIN Ders d ON s.Ders_id = d.Ders_id
            LEFT JOIN Sinav_Gozetmen sg ON sp.Sinav_programi_id = sg.Sinav_programi_id
            WHERE sp.Akademik_donem_id = @DonemId AND d.Bolum_id != @BolumId";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@DonemId", akademikDonemId);
                    cmd.Parameters.AddWithValue("@BolumId", bolumId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            occupied.Add(new OccupiedExamResource
                            {
                                RoomId = Convert.ToInt32(reader["Sinif_id"]),
                                Date = Convert.ToDateTime(reader["Sinav_tarihi"]),
                                StartTime = (TimeSpan)reader["Baslangic_saati"],
                                EndTime = (TimeSpan)reader["Bitis_saati"],
                                GozetmenId = reader["Kullanici_id"] != DBNull.Value ? Convert.ToInt32(reader["Kullanici_id"]) : (int?)null
                            });
                        }
                    }
                }
            }
            return occupied;
        }

        public static void SaveExamScheduleToDb(ExamSolution solution, List<Exam> exams, int akademikDonemId, int bolumId, int sinavTipiId)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                string deleteQuery = @"
            DELETE sg FROM Sinav_Gozetmen sg
            INNER JOIN Sinav_Programi sp ON sg.Sinav_programi_id = sp.Sinav_programi_id
            INNER JOIN Sinav s ON sp.Sinav_id = s.Sinav_id
            INNER JOIN Ders d ON s.Ders_id = d.Ders_id
            WHERE d.Bolum_id = @BolumId AND s.Sinav_tipi_id = @SinavTipiId AND sp.Akademik_donem_id = @DonemId;

            DELETE sp FROM Sinav_Programi sp
            INNER JOIN Sinav s ON sp.Sinav_id = s.Sinav_id
            INNER JOIN Ders d ON s.Ders_id = d.Ders_id
            WHERE d.Bolum_id = @BolumId AND s.Sinav_tipi_id = @SinavTipiId AND sp.Akademik_donem_id = @DonemId;";

                using (SqlCommand deleteCmd = new SqlCommand(deleteQuery, conn))
                {
                    deleteCmd.Parameters.AddWithValue("@BolumId", bolumId);
                    deleteCmd.Parameters.AddWithValue("@SinavTipiId", sinavTipiId);
                    deleteCmd.Parameters.AddWithValue("@DonemId", akademikDonemId);
                    deleteCmd.ExecuteNonQuery();
                }

                foreach (var entry in solution.Entries)
                {
                    string insertQuery = @"
                INSERT INTO Sinav_Programi (Sinav_id, Sinif_id, Sinav_tarihi, Gun, Baslangic_saati, Bitis_saati, Akademik_donem_id)
                VALUES (@SinavId, @SinifId, @SinavTarihi, @Gun, @Baslangic, @Bitis, @DonemId);
                SELECT SCOPE_IDENTITY();";

                    int sinavProgramiId;
                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@SinavId", entry.ExamId);
                        cmd.Parameters.AddWithValue("@SinifId", entry.RoomId);
                        cmd.Parameters.AddWithValue("@SinavTarihi", entry.ExamDate.Date);
                        cmd.Parameters.AddWithValue("@Gun", entry.ExamDate.DayOfWeek.ToString());
                        cmd.Parameters.AddWithValue("@Baslangic", entry.StartTime);
                        cmd.Parameters.AddWithValue("@Bitis", entry.EndTime);
                        cmd.Parameters.AddWithValue("@DonemId", akademikDonemId);
                        sinavProgramiId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    foreach (var gId in new[] { entry.Gozetmen1Id, entry.Gozetmen2Id })
                    {
                        string gQuery = "INSERT INTO Sinav_Gozetmen (Sinav_programi_id, Kullanici_id) VALUES (@spId, @kId)";
                        using (SqlCommand gCmd = new SqlCommand(gQuery, conn))
                        {
                            gCmd.Parameters.AddWithValue("@spId", sinavProgramiId);
                            gCmd.Parameters.AddWithValue("@kId", gId);
                            gCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        public static (DateTime startDate, DateTime endDate) GetExamDateRange(int sinavTipiId)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string query = "SELECT Baslangic_Tarihi, Bitis_Tarihi FROM Sinav_Tipi WHERE Sinav_tipi_id = @id";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", sinavTipiId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return (Convert.ToDateTime(reader["Baslangic_Tarihi"]),
                                    Convert.ToDateTime(reader["Bitis_Tarihi"]));
                        }
                    }
                }
            }
            return (DateTime.Today, DateTime.Today.AddDays(7));
        }
    }
}