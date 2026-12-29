using Microsoft.AspNetCore.Identity;

namespace Moka.Models
{
    public class ApplicationUser : IdentityUser
    {
        public bool IsActive { get; set; } = true;
    }
}