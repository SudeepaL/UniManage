using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class Enrollment
    {
        [Key]
        public int EnrollmentId { get; set; }

        public int StudentId { get; set; }
        public Student Student { get; set; }

        public int CourseId { get; set; }
        public Course Course { get; set; }

        public DateTime EnrollmentDate { get; set; }
        public string Status { get; set; } // "Active", "Completed", "Dropped"
        public double? FinalGrade { get; set; }
    }
}