namespace Ders_Sinav_Programi.Algorithm.Models
{
    public class Exam
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public int Duration { get; set; }
        public int StudentCount { get; set; }
        public string CourseName { get; set; }
        public int BolumId { get; set; }
        public int SinifDuzeyiId { get; set; }
        public bool IsLab { get; set; }
    }
}
