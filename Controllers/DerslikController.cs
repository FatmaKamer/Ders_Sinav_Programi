using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using Ders_Sinav_Programi.Helpers;
using Ders_Sinav_Programi.Models;

namespace Ders_Sinav_Programi.Controllers
{
    [Authorize(Roles = "Dekan")]
    public class DerslikController : Controller
    {
        private readonly DbHelper _db;
        public DerslikController(DbHelper db) { _db = db; }

        public IActionResult Index()
        {
            var model = new DerslikYonetimiViewModel();
            using (var conn = _db.GetConnection())
            {
                conn.Open();
                string q = @"
                    SELECT s.Sinif_id, s.Blok, s.Kat, s.Kapasite, s.Sinif_tipi_id, st.Sinif_tipi_adi, 
                           s.Kullanim_Kapsami, s.Kullanim_Turu,s.Bolum_id, b.Bolum_adi
                    FROM Sinif s
                    LEFT JOIN Sinif_Tipi st ON s.Sinif_tipi_id = st.Sinif_tipi_id
                    LEFT JOIN Bolum b ON s.Bolum_id = b.Bolum_id
                    ORDER BY s.Blok, s.Kat, s.Sinif_id";
                using (var cmd = new SqlCommand(q, conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        model.Derslikler.Add(new DerslikModel
                        {
                            Id = Convert.ToInt32(r["Sinif_id"]),
                            Blok = r["Blok"].ToString(),
                            Kat = Convert.ToInt32(r["Kat"]),
                            Kapasite = Convert.ToInt32(r["Kapasite"]),
                            SinifTipiId = Convert.ToInt32(r["Sinif_tipi_id"]),
                            SinifTipiAdi = r["Sinif_tipi_adi"]?.ToString() ?? "",
                            KullanimKapsami = r["Kullanim_Kapsami"]?.ToString() ?? "Fakulte",
                            KullanimTuru = r["Kullanim_Turu"]?.ToString() ?? "HerIkisi",
                            BolumId = r["Bolum_id"] != DBNull.Value ? Convert.ToInt32(r["Bolum_id"]) : (int?)null,
                            BolumAdi = r["Bolum_adi"]?.ToString() ?? ""
                        });
                    }
                }

                using (var cmd = new SqlCommand("SELECT Sinif_tipi_id, Sinif_tipi_adi FROM Sinif_Tipi", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) model.SinifTipleri.Add(new SinifTipiModel { Id = (int)r["Sinif_tipi_id"], Ad = r["Sinif_tipi_adi"].ToString() });

                using (var cmd = new SqlCommand("SELECT Bolum_id, Bolum_adi FROM Bolum", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) model.Bolumler.Add(new BolumModel { Id = (int)r["Bolum_id"], Ad = r["Bolum_adi"].ToString() });
            }
            return View(model);
        }

        [HttpPost]
        public IActionResult Ekle([FromBody] DerslikModel model)
        {
            if (model == null)
                return Json(new { success = false, message = "Geçersiz veri." });

            if (model.SinifTipiId <= 0)
                return Json(new { success = false, message = "Lütfen bir sınıf tipi seçin." });

            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    string q = @"INSERT INTO Sinif (Blok, Kat, Kapasite, Sinif_tipi_id, Kullanim_Kapsami, Kullanim_Turu,Bolum_id, Projeksiyon_var_mi, Bilgisayar_var_mi, Sira_sayisi)
                         VALUES (@blok, @kat, @kapasite, @tip, @kapsam, @bolum, 1, 0, 0)";
                    using (var cmd = new SqlCommand(q, conn))
                    {
                        cmd.Parameters.AddWithValue("@blok", model.Blok ?? "");
                        cmd.Parameters.AddWithValue("@kat", model.Kat);
                        cmd.Parameters.AddWithValue("@kapasite", model.Kapasite);
                        cmd.Parameters.AddWithValue("@tip", model.SinifTipiId);
                        cmd.Parameters.AddWithValue("@kapsam", model.KullanimKapsami ?? "Fakulte");
                        cmd.Parameters.AddWithValue("@tur", model.KullanimTuru ?? "HerIkisi");
                        cmd.Parameters.AddWithValue("@bolum", model.KullanimKapsami == "Bolum" && model.BolumId.HasValue ? (object)model.BolumId.Value : DBNull.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public IActionResult Sil(int id)
        {
            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    var check = new SqlCommand("SELECT COUNT(*) FROM Ders_Programi WHERE Sinif_id = @id", conn);
                    check.Parameters.AddWithValue("@id", id);
                    int count = (int)check.ExecuteScalar();
                    if (count > 0) return Json(new { success = false, message = "Bu derslik programa atanmış, silinemez." });

                    using (var cmd = new SqlCommand("DELETE FROM Sinif WHERE Sinif_id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }
    }
}