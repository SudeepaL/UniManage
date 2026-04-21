using Microsoft.AspNetCore.Identity;

namespace UniManage.Models
{
    public class User : IdentityUser
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
        
        public DateTime CreatedAt { get; set; }
        public string? ProfilePhoto { get; set; }
    }
}