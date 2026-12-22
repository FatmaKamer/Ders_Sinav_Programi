namespace Ders_Sinav_Programi.Algorithm.Models
{
    public class OccupiedExamResource
    {
        public int RoomId { get; set; }
        public DateTime Date { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int? GozetmenId { get; set; }
    }
}
