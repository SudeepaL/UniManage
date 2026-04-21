using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class Student
    {
        [Key]
        public int StudentId { get; set; }

        public string UserId { get; set; } // Foreign key to User
        public User User { get; set; }

        public string StudentNumber { get; set; }
        public string Department { get; set; }
        public int Year { get; set; }

        // Navigation properties
        public ICollection<Enrollment> Enrollments { get; set; }
        public ICollection<AssignmentSubmission> Submissions { get; set; }
    }
}