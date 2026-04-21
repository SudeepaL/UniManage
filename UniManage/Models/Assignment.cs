using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class Assignment
    {
        [Key]
        public int AssignmentId { get; set; }

        [Required]
        public string Title { get; set; }

        public string Description { get; set; }
        public DateTime DueDate { get; set; }
        public int MaxMarks { get; set; }

        // Foreign key
        public int CourseId { get; set; }
        public Course Course { get; set; }

        // Navigation property
        public ICollection<AssignmentSubmission> Submissions { get; set; }
    }
}