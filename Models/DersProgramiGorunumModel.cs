namespace Ders_Sinav_Programi.Models
{
    public class DersProgramiGorunumModel
    {
        public int Gun { get; set; }
        public int Saat { get; set; }
        public string DersKodu { get; set; }
        public string DersAdi { get; set; }
        public string SinifAdi { get; set; }
        public string HocaAdi { get; set; }
        public int SinifDuzeyiId { get; set; }
        public int DersProgramiId { get; set; }
        public int DersId { get; set; }
        public int SinifId { get; set; }
    }
}