using Ders_Sinav_Programi.Algorithm.Solution;
using Ders_Sinav_Programi.Helpers;
using Ders_Sinav_Programi.Models;
using Ders_Sinav_Programi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace Ders_Sinav_Programi.Controllers
{
    [Authorize(Roles = "Dekan,BolumBaskani,BolumEditoru")]
    public class ScheduleController : Controller
    {
        private readonly AlgorithmService _algorithmService = new AlgorithmService();
        private readonly CurrentUserService _currentUser;
        private readonly DbHelper _db;
        public ScheduleController(CurrentUserService currentUser, DbHelper db)
        {
            _currentUser = currentUser;
            _db = db;
        }

        public IActionResult Generate()
        {
            var donemler = new List<AkademikDonemModel>();
            var bolumler = new List<BolumModel>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT Akademik_donem_id, Yil, Donem FROM Akademik_Donem ORDER BY Yil DESC", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) donemler.Add(new AkademikDonemModel { Id = (int)r["Akademik_donem_id"], Yil = (int)r["Yil"], Donem = r["Donem"].ToString() });

                string bolumSorgu = "SELECT Bolum_id, Bolum_adi FROM Bolum";
                using (var cmd = new SqlCommand(bolumSorgu, conn))
                {
                    if (!_currentUser.IsDekan && _currentUser.BolumId.HasValue)
                    {
                        cmd.CommandText += " WHERE Bolum_id = @bId";
                        cmd.Parameters.AddWithValue("@bId", _currentUser.BolumId.Value);
                    }
                    using (var r = cmd.ExecuteReader())
                        while (r.Read()) bolumler.Add(new BolumModel { Id = (int)r["Bolum_id"], Ad = r["Bolum_adi"].ToString() });
                }
            }

            ViewBag.Donemler = donemler;
            ViewBag.Bolumler = bolumler;
            return View();
        }

        [HttpPost]
        public IActionResult Generate(int bolumId, int donemId)
        {
            if (!_currentUser.IsDekan && _currentUser.BolumId.HasValue)
            {
                bolumId = _currentUser.BolumId.Value;
            }

            ViewBag.BolumId = bolumId;
            ViewBag.DonemId = donemId;
            ViewBag.Message = "Algoritma çalışıyor, lütfen bekleyin...";

            ScheduleSolution result = _algorithmService.GenerateSchedule(bolumId, donemId);

            ViewBag.Hard = result.HardViolations;
            ViewBag.Soft = result.SoftCost;
            ViewBag.Message = null;

            return View(result);
        }

        public IActionResult ViewSchedule(int bolumId = 1, int donemId = 1, int sinifDuzeyiId = 1)
        {
            if (!_currentUser.IsDekan && _currentUser.BolumId.HasValue)
            {
                bolumId = _currentUser.BolumId.Value;
            }
            var scheduleList = _algorithmService.GetScheduleFromDb(bolumId, donemId, sinifDuzeyiId);

            ViewBag.BolumId = bolumId;
            ViewBag.DonemId = donemId;
            ViewBag.SinifDuzeyiId = sinifDuzeyiId;

            return View(scheduleList);
        }

        public IActionResult GenerateExam()
        {
            var donemler = new List<AkademikDonemModel>();
            var bolumler = new List<BolumModel>();

            using (var conn = _db.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT Akademik_donem_id, Yil, Donem FROM Akademik_Donem ORDER BY Yil DESC", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) donemler.Add(new AkademikDonemModel { Id = (int)r["Akademik_donem_id"], Yil = (int)r["Yil"], Donem = r["Donem"].ToString() });

                string bolumSorgu = "SELECT Bolum_id, Bolum_adi FROM Bolum";
                using (var cmd = new SqlCommand(bolumSorgu, conn))
                {
                    if (!_currentUser.IsDekan && _currentUser.BolumId.HasValue)
                    {
                        cmd.CommandText += " WHERE Bolum_id = @bId";
                        cmd.Parameters.AddWithValue("@bId", _currentUser.BolumId.Value);
                    }
                    using (var r = cmd.ExecuteReader())
                        while (r.Read()) bolumler.Add(new BolumModel { Id = (int)r["Bolum_id"], Ad = r["Bolum_adi"].ToString() });
                }
            }

            ViewBag.Donemler = donemler;
            ViewBag.Bolumler = bolumler;
            return View();
        }

        [HttpPost]
        public IActionResult GenerateExam(int bolumId, int sinavTipiId, int donemId)
        {
            if (!_currentUser.IsDekan && _currentUser.BolumId.HasValue)
            {
                bolumId = _currentUser.BolumId.Value;
            }

            var donemler = new List<AkademikDonemModel>();
            var bolumler = new List<BolumModel>();
            using (var conn = _db.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT Akademik_donem_id, Yil, Donem FROM Akademik_Donem ORDER BY Yil DESC", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) donemler.Add(new AkademikDonemModel { Id = (int)r["Akademik_donem_id"], Yil = (int)r["Yil"], Donem = r["Donem"].ToString() });

                string bolumSorgu = "SELECT Bolum_id, Bolum_adi FROM Bolum";
                using (var cmd = new SqlCommand(bolumSorgu, conn))
                {
                    if (!_currentUser.IsDekan && _currentUser.BolumId.HasValue)
                    {
                        cmd.CommandText += " WHERE Bolum_id = @bId";
                        cmd.Parameters.AddWithValue("@bId", _currentUser.BolumId.Value);
                    }
                    using (var r = cmd.ExecuteReader())
                        while (r.Read()) bolumler.Add(new BolumModel { Id = (int)r["Bolum_id"], Ad = r["Bolum_adi"].ToString() });
                }
            }
            ViewBag.Donemler = donemler;
            ViewBag.Bolumler = bolumler;

            ViewBag.BolumId = bolumId;
            ViewBag.SinavTipiId = sinavTipiId;
            ViewBag.DonemId = donemId;
            ViewBag.Message = "Sınav programı oluşturuluyor, lütfen bekleyin...";

            var result = _algorithmService.GenerateExamSchedule(bolumId, sinavTipiId, donemId);

            ViewBag.Hard = result.HardViolations;
            ViewBag.Soft = result.SoftCost;
            ViewBag.Message = null;

            return View(result);
        }

        public IActionResult ViewExamSchedule(int bolumId = 1, int sinavTipiId = 1, int donemId = 1)
        {
            if (!_currentUser.IsDekan && _currentUser.BolumId.HasValue)
            {
                bolumId = _currentUser.BolumId.Value;
            }

            var examList = _algorithmService.GetExamScheduleFromDb(bolumId, sinavTipiId, donemId);

            ViewBag.BolumId = bolumId;
            ViewBag.SinavTipiId = sinavTipiId;
            ViewBag.DonemId = donemId;

            return View(examList);
        }

        // Edit Sayfası (GET)
        public IActionResult EditSchedule(int bolumId = 1, int donemId = 1, int sinifDuzeyiId = 1)
        {
            string bolumAdi = "";
            using (var conn = _db.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT Bolum_adi FROM Bolum WHERE Bolum_id = @bId", conn))
                {
                    cmd.Parameters.AddWithValue("@bId", bolumId);
                    bolumAdi = cmd.ExecuteScalar()?.ToString() ?? "";
                }
            }
            ViewBag.BolumAdi = bolumAdi;

            if (!_currentUser.IsDekan && _currentUser.BolumId.HasValue)
            {
                bolumId = _currentUser.BolumId.Value;
            }

            var scheduleList = _algorithmService.GetScheduleFromDb(bolumId, donemId, sinifDuzeyiId);

            ViewBag.BolumId = bolumId;
            ViewBag.DonemId = donemId;
            ViewBag.SinifDuzeyiId = sinifDuzeyiId;

            // Derslikleri çek (sürükle-bırak için)
            var derslikler = new List<SinifModel>();
            using (var conn = _db.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT Sinif_id, Blok, Kat, Kapasite FROM Sinif " +
                    "WHERE Kullanim_Kapsami = 'Fakulte' OR (Kullanim_Kapsami = 'Bolum' AND Bolum_id = @bId) OR Kullanim_Kapsami = 'Ortak'", conn))
                {
                    cmd.Parameters.AddWithValue("@bId", bolumId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            derslikler.Add(new SinifModel
                            {
                                Id = (int)r["Sinif_id"],
                                Ad = $"{r["Blok"]}-{r["Kat"]}-{r["Sinif_id"]}",
                                Kapasite = (int)r["Kapasite"]
                            });
                        }
                    }
                }
            }
            ViewBag.Derslikler = derslikler;

            return View(scheduleList);
        }

        // Çakışma Kontrolü (AJAX)
        [HttpPost]
        public JsonResult CheckConflict([FromBody] ScheduleChangeModel model)
        {
            int dersProgramiId = model.DersProgramiId;
            int yeniGun = model.YeniGun;
            int yeniSaat = model.YeniSaat;
            int yeniSinifId = model.YeniSinifId;
            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();

                    // Dersin bilgilerini al
                    var dersCmd = new SqlCommand(@"
                SELECT dp.Ders_id, dp.Kullanici_id, d.Bolum_id, d.Sinif_duzeyi_id, d.Ogrenci_sayisi, d.Ders_tipi_id
                FROM Ders_Programi dp
                INNER JOIN Ders d ON dp.Ders_id = d.Ders_id
                WHERE dp.Ders_programi_id = @id", conn);
                    dersCmd.Parameters.AddWithValue("@id", dersProgramiId);

                    int dersId = 0, kullaniciId = 0, bolumId = 0, sinifDuzeyiId = 0, ogrenciSayisi = 0, dersTipiId = 0;
                    using (var r = dersCmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            dersId = Convert.ToInt32(r["Ders_id"]);
                            kullaniciId = Convert.ToInt32(r["Kullanici_id"]);
                            bolumId = Convert.ToInt32(r["Bolum_id"]);
                            sinifDuzeyiId = Convert.ToInt32(r["Sinif_duzeyi_id"]);
                            ogrenciSayisi = Convert.ToInt32(r["Ogrenci_sayisi"]);
                            dersTipiId = Convert.ToInt32(r["Ders_tipi_id"]);
                        }
                    }

                    var conflicts = new List<string>();

                    // 1. Hoca çakışması
                    var hocaCmd = new SqlCommand(@"
                SELECT COUNT(*) FROM Ders_Programi dp
                WHERE dp.Kullanici_id = @kId AND dp.Gun = @gun AND dp.Zaman_dilimi_id = @saat
                AND dp.Ders_programi_id != @id", conn);
                    hocaCmd.Parameters.AddWithValue("@kId", kullaniciId);
                    hocaCmd.Parameters.AddWithValue("@gun", yeniGun);
                    hocaCmd.Parameters.AddWithValue("@saat", yeniSaat);
                    hocaCmd.Parameters.AddWithValue("@id", dersProgramiId);
                    if ((int)hocaCmd.ExecuteScalar() > 0)
                        conflicts.Add("Hoca çakışması: Bu hocanın aynı saatte başka dersi var.");

                    // 2. Derslik çakışması
                    var derslikCmd = new SqlCommand(@"
                SELECT COUNT(*) FROM Ders_Programi dp
                WHERE dp.Sinif_id = @sId AND dp.Gun = @gun AND dp.Zaman_dilimi_id = @saat
                AND dp.Ders_programi_id != @id", conn);
                    derslikCmd.Parameters.AddWithValue("@sId", yeniSinifId);
                    derslikCmd.Parameters.AddWithValue("@gun", yeniGun);
                    derslikCmd.Parameters.AddWithValue("@saat", yeniSaat);
                    derslikCmd.Parameters.AddWithValue("@id", dersProgramiId);
                    if ((int)derslikCmd.ExecuteScalar() > 0)
                        conflicts.Add("Derslik çakışması: Bu derslik aynı saatte başka ders tarafından kullanılıyor.");

                    // 3. Öğrenci grubu çakışması
                    var ogrenciCmd = new SqlCommand(@"
                SELECT COUNT(*) FROM Ders_Programi dp
                INNER JOIN Ders d ON dp.Ders_id = d.Ders_id
                WHERE d.Sinif_duzeyi_id = @sdId AND dp.Gun = @gun AND dp.Zaman_dilimi_id = @saat
                AND dp.Ders_programi_id != @id", conn);
                    ogrenciCmd.Parameters.AddWithValue("@sdId", sinifDuzeyiId);
                    ogrenciCmd.Parameters.AddWithValue("@gun", yeniGun);
                    ogrenciCmd.Parameters.AddWithValue("@saat", yeniSaat);
                    ogrenciCmd.Parameters.AddWithValue("@id", dersProgramiId);
                    if ((int)ogrenciCmd.ExecuteScalar() > 0)
                        conflicts.Add("Öğrenci grubu çakışması: Aynı sınıf düzeyinin bu saatte başka dersi var.");

                    // 4. Kapasite kontrolü
                    var kapasiteCmd = new SqlCommand("SELECT Kapasite FROM Sinif WHERE Sinif_id = @sId", conn);
                    kapasiteCmd.Parameters.AddWithValue("@sId", yeniSinifId);
                    var kapasiteObj = kapasiteCmd.ExecuteScalar();
                    if (kapasiteObj != null && Convert.ToInt32(kapasiteObj) < ogrenciSayisi)
                        conflicts.Add("Kapasite yetersiz: Derslik kapasitesi öğrenci sayısından küçük.");

                    return Json(new { success = conflicts.Count == 0, conflicts = conflicts });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, conflicts = new List<string> { "Hata: " + ex.Message } });
            }
        }

        // Kaydet (AJAX)
        [HttpPost]
        public JsonResult SaveScheduleChanges(List<ScheduleChangeModel> changes)
        {
            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    foreach (var change in changes)
                    {
                        string query = @"
                    UPDATE Ders_Programi 
                    SET Gun = @gun, Zaman_dilimi_id = @saat, Sinif_id = @sinifId
                    WHERE Ders_programi_id = @id";
                        using (var cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@gun", change.YeniGun);
                            cmd.Parameters.AddWithValue("@saat", change.YeniSaat);
                            cmd.Parameters.AddWithValue("@sinifId", change.YeniSinifId);
                            cmd.Parameters.AddWithValue("@id", change.DersProgramiId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }

    public class ScheduleChangeModel
    {
        public int DersProgramiId { get; set; }
        public int YeniGun { get; set; }
        public int YeniSaat { get; set; }
        public int YeniSinifId { get; set; }
    }
    public class SinifModel
    {
        public int Id { get; set; }
        public string Ad { get; set; }
        public int Kapasite { get; set; }
    }
}