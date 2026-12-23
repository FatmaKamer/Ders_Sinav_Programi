namespace Ders_Sinav_Programi.Models
{
    public class ExamScheduleViewModel
    {
        public int SinavProgramiId { get; set; }
        public DateTime SinavTarihi { get; set; }
        public TimeSpan BaslangicSaati { get; set; }
        public TimeSpan BitisSaati { get; set; }
        public string DersAdi { get; set; }
        public int Sure { get; set; }
        public int OgrenciSayisi { get; set; }
        public string SinifAdi { get; set; }
        public int Kapasite { get; set; }
        public List<string> Gozetmenler { get; set; } = new List<string>();
    }
}