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
    }
}