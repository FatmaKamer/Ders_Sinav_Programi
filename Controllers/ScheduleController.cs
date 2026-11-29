using Ders_Sinav_Programi.Algorithm.Solution;
using Ders_Sinav_Programi.Helpers;
using Ders_Sinav_Programi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ders_Sinav_Programi.Controllers
{
    [Authorize(Roles = "Dekan,BolumBaskani,BolumEditoru")]
    public class ScheduleController : Controller
    {
        private readonly AlgorithmService _algorithmService = new AlgorithmService();
        private readonly CurrentUserService _currentUser;
        public ScheduleController(CurrentUserService currentUser)
        {
            _currentUser = currentUser;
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
    }
}