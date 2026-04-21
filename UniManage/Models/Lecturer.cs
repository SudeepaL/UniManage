using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class Lecturer
    {
        [Key]
        public int LecturerId { get; set; }

        public string UserId { get; set; } // Foreign key to User
        public User User { get; set; }

        public string EmployeeNumber { get; set; }
        public string Department { get; set; }
        public string Specialization { get; set; }

        // Navigation properties
        public ICollection<Course> Courses { get; set; }
    }
}