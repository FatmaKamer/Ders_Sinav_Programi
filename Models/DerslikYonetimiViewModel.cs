namespace Ders_Sinav_Programi.Models
{
    public class DerslikYonetimiViewModel
    {
        public List<DerslikModel> Derslikler { get; set; } = new List<DerslikModel>();
        public List<SinifTipiModel> SinifTipleri { get; set; } = new List<SinifTipiModel>();
        public List<BolumModel> Bolumler { get; set; } = new List<BolumModel>();
    }

    public class DerslikModel
    {
        public int Id { get; set; }
        public string Blok { get; set; }
        public int Kat { get; set; }
        public int Kapasite { get; set; }
        public int SinifTipiId { get; set; }
        public string SinifTipiAdi { get; set; }
        public string KullanimKapsami { get; set; }
        public int? BolumId { get; set; }
        public string BolumAdi { get; set; }
        public string KullanimTuru { get; set; }
    }
}