using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class AssignmentSubmission
    {
        [Key]
        public int SubmissionId { get; set; }

        public int AssignmentId { get; set; }
        public Assignment Assignment { get; set; }

        public int StudentId { get; set; }
        public Student Student { get; set; }

        public DateTime SubmissionDate { get; set; }
        public string FilePath { get; set; }
        public int? MarksObtained { get; set; }
        public string Feedback { get; set; }
        public string Status { get; set; } // "Submitted", "Graded", "Late"
    }
}