using Microsoft.AspNetCore.Identity;

namespace Hospital_Management_System.Data
{
    // Add profile data for application users by adding properties to the ApplicationUser class
    public class ApplicationUser : IdentityUser
    {
        [System.ComponentModel.DataAnnotations.StringLength(120)]
        public string? FullName { get; set; }
    }

}
