using System.ComponentModel.DataAnnotations;

namespace LVCloneExam.Models;

/// <summary>
/// Audit log of registration submissions (including failures).
/// NOTE: We intentionally DO NOT store passwords.
/// </summary>
public class RegistrationAttempt
{
    public int Id { get; set; }

    /// <summary>Filled when a user account was successfully created.</summary>
    [StringLength(450)]
    public string? UserId { get; set; }

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = "";

    [StringLength(120)]
    public string? FullName { get; set; }

    [StringLength(30)]
    public string? Phone { get; set; }

    public bool IsSuccess { get; set; }

    /// <summary>
    /// Text reasons joined by new lines.
    /// Example: "Email sai định dạng\nMật khẩu phải có ít nhất 1 chữ hoa".
    /// </summary>
    [StringLength(2000)]
    public string? FailureReasons { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [StringLength(80)]
    public string? IpAddress { get; set; }

    [StringLength(400)]
    public string? UserAgent { get; set; }
}
