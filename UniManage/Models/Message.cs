using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class Message
    {
        [Key]
        public int MessageId { get; set; }

        public string SenderId { get; set; }
        public User Sender { get; set; }

        public string ReceiverId { get; set; }
        public User Receiver { get; set; }

        [Required]
        public string Subject { get; set; }

        [Required]
        public string Body { get; set; }

        public DateTime SentDate { get; set; }
        public bool IsRead { get; set; }
    }
}