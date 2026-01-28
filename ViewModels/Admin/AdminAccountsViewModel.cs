namespace LVCloneExam.ViewModels.Admin;

public class AdminAccountsViewModel
{
    public List<AdminUserRow> SuccessfulUsers { get; set; } = new();
    public List<AdminFailedRegistrationRow> FailedRegistrations { get; set; } = new();
}

public class AdminUserRow
{
    public string Id { get; set; } = "";
    public string Email { get; set; } = "";
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string Roles { get; set; } = "";
    public DateTime? RegisteredAt { get; set; }
    public int OrderCount { get; set; }
    public bool IsSeedAdmin { get; set; }
}

public class AdminFailedRegistrationRow
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Email { get; set; } = "";
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? FailureReasons { get; set; }
    public string? IpAddress { get; set; }
}
