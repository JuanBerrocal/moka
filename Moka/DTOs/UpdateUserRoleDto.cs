
using System.ComponentModel.DataAnnotations;

namespace Moka.DTOs
{
    public class UpdateUserRoleDto
    {
        [Required(ErrorMessage = "Role is required.")]
        [RegularExpression(
            "^(Administrator|Worker)$",
            ErrorMessage = "Role must be Administrator or Worker.")]
        public string Role { get; set; } = string.Empty;
    }
}
