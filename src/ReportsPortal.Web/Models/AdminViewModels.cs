using System.ComponentModel.DataAnnotations;

namespace ReportsPortal.Web.Models;

public class UserListItem
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsAdmin { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UserFormViewModel
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "FieldRequired")]
    [StringLength(200)]
    [Display(Name = "FullName")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "FieldRequired")]
    [EmailAddress(ErrorMessage = "InvalidEmail")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "PasswordTooShort")]
    [Display(Name = "Password")]
    public string? Password { get; set; }

    [Display(Name = "IsAdmin")]
    public bool IsAdmin { get; set; }
}

public class ResetPasswordViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "FieldRequired")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "PasswordTooShort")]
    [Display(Name = "NewPassword")]
    public string NewPassword { get; set; } = string.Empty;
}

public class CategoryFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "FieldRequired")]
    [StringLength(100)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "DisplayOrder")]
    public int DisplayOrder { get; set; }
}
