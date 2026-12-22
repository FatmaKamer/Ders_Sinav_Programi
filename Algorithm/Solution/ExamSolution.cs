using System;
using System.Collections.Generic;

namespace Ders_Sinav_Programi.Algorithm.Solution
{
    public class ExamSolution
    {
        public List<ExamEntry> Entries { get; set; } = new List<ExamEntry>();
        public int HardViolations { get; set; }
        public int SoftCost { get; set; }

        public ExamSolution Clone()
        {
            var clone = new ExamSolution
            {
                HardViolations = this.HardViolations,
                SoftCost = this.SoftCost
            };
            foreach (var entry in this.Entries)
                clone.Entries.Add(entry.Clone());
            return clone;
        }
    }

    public class ExamEntry
    {
        public int ExamId { get; set; }
        public int CourseId { get; set; }
        public DateTime ExamDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int RoomId { get; set; }
        public int Gozetmen1Id { get; set; }
        public int Gozetmen2Id { get; set; }
        public int Duration { get; set; }

        public ExamEntry Clone()
        {
            return new ExamEntry
            {
                ExamId = this.ExamId,
                CourseId = this.CourseId,
                ExamDate = this.ExamDate,
                StartTime = this.StartTime,
                EndTime = this.EndTime,
                RoomId = this.RoomId,
                Gozetmen1Id = this.Gozetmen1Id,
                Gozetmen2Id = this.Gozetmen2Id,
                Duration = this.Duration
            };
        }
    }
}