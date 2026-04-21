using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class Course
    {
        [Key]
        public int CourseId { get; set; }

        [Required]
        public string CourseCode { get; set; }

        [Required]
        public string CourseName { get; set; }

        public string Description { get; set; }
        public int Credits { get; set; }
        public int MaxStudents { get; set; }

        // Foreign key
        public int LecturerId { get; set; }
        public Lecturer Lecturer { get; set; }

        // Navigation properties
        public ICollection<Enrollment> Enrollments { get; set; }
        public ICollection<Assignment> Assignments { get; set; }
    }
}