using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class TimetableEntry
    {
        [Key]
        public int TimetableId { get; set; }

        public int CourseId { get; set; }
        public Course Course { get; set; }

        [Required]
        public string DayOfWeek { get; set; } // Monday, Tuesday, etc.

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Required]
        public string Room { get; set; }

        public string Notes { get; set; }
    }
}