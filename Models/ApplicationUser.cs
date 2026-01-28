using Microsoft.AspNetCore.Identity;

namespace LVCloneExam.Models;

public class ApplicationUser : IdentityUser
{
    public string? FullName { get; set; }
}
