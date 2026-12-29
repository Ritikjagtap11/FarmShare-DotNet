using FarmShare.Enums;
using System.ComponentModel.DataAnnotations;

namespace FarmShare.DTOs
{
    public class RegisterDto : IValidatableObject
    {
        [Required(ErrorMessage = "Name is required")]
        [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email address")]
        [StringLength(254)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required")]
        [Phone(ErrorMessage = "Enter a valid phone number")]
        [StringLength(20)]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "Password must be between 8 and 100 characters")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm password is required")]
        [Compare(nameof(Password),
            ErrorMessage = "Password and confirm password do not match")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a role")]
        public UserRole? Role { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (Role.HasValue && !Enum.IsDefined(typeof(UserRole), Role.Value))
            {
                yield return new ValidationResult(
                    "Invalid role selected",
                    new[] { nameof(Role) });
            }
            else if (Role == UserRole.Admin)
            {
                yield return new ValidationResult(
                    "Admin registration is not allowed",
                    new[] { nameof(Role) });
            }
        }
    }
}
