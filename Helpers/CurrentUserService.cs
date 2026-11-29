using System.Security.Claims;

namespace Ders_Sinav_Programi.Helpers
{
    public class CurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public int? KullaniciId => int.TryParse(_httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

        public int? BolumId => int.TryParse(_httpContextAccessor.HttpContext?.User?.FindFirst("BolumId")?.Value, out var id) ? id : null;

        public string RolAdi => _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value ?? "";

        public bool IsDekan => RolAdi == "Dekan";

        public bool BaskaBolumeErisemez => !IsDekan && BolumId.HasValue;
    }
}