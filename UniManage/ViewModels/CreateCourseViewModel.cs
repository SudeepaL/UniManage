using System.ComponentModel.DataAnnotations;

namespace UniManage.ViewModels
{
    public class CreateCourseViewModel
    {
        [Required]
        [Display(Name = "Course Code")]
        public string CourseCode { get; set; }

        [Required]
        [Display(Name = "Course Name")]
        public string CourseName { get; set; }

        [Display(Name = "Description")]
        public string Description { get; set; }

        [Required]
        [Display(Name = "Credits")]
        public int Credits { get; set; }

        [Required]
        [Display(Name = "Maximum Students")]
        public int MaxStudents { get; set; }

        [Required]
        [Display(Name = "Assign Lecturer")]
        public int LecturerId { get; set; }
    }
}