using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CivicPulse.Models.Entities;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Department { get; set; }

    [MaxLength(50)]
    public string RoleName { get; set; } = "Citizen";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual ICollection<Issue> ReportedIssues { get; set; } = new List<Issue>();
    public virtual ICollection<Issue> AssignedIssues { get; set; } = new List<Issue>();
    public virtual ICollection<IssueStatusHistory> StatusChanges { get; set; } = new List<IssueStatusHistory>();
    public virtual ICollection<IssueVote> Votes { get; set; } = new List<IssueVote>();
}
