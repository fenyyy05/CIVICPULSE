namespace CivicPulse.Models.Enums;

public enum IssueStatus
{
    Submitted = 0,
    Verified = 1,
    Assigned = 2,
    InProgress = 3,
    Resolved = 4,
    Rejected = 5
}

public enum PriorityBand
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public static class UserRoleNames
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";
    public const string Citizen = "Citizen";
}
