using System.ComponentModel.DataAnnotations;
using ADSimulator.Data;

namespace ADSimulator.Models
{
    public class OUViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "OU Name is required")]
        [StringLength(100, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [StringLength(300)]
        public string Description { get; set; } = string.Empty;
    }

    public class CreateUserViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be 3-50 chars")]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        public int OUId { get; set; }

        public bool IsEnabled { get; set; } = true;

        public List<OrganizationalUnit> OUs { get; set; } = new();
    }

    public class LoginSimulatorViewModel
    {
        [Required(ErrorMessage = "Username is required")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        public string Password { get; set; } = string.Empty;

        public string? ResultMessage { get; set; }
        public string? ResultType { get; set; } // success, danger, warning
        public ADUser? AuthenticatedUser { get; set; }
    }

    public class DashboardViewModel
    {
        public int TotalOUs { get; set; }
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int LockedUsers { get; set; }
        public int DisabledUsers { get; set; }
        public List<OrganizationalUnit> RecentOUs { get; set; } = new();
    }

    public class UserListViewModel
    {
        public List<ADUser> Users { get; set; } = new();
        public string? SearchQuery { get; set; }
        public int? FilterOUId { get; set; }
        public List<OrganizationalUnit> OUs { get; set; } = new();
    }
}
