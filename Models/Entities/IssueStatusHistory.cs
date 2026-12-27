using System.ComponentModel.DataAnnotations;
using CivicPulse.Models.Enums;

namespace CivicPulse.Models.Entities;

public class IssueStatusHistory
{
    public int Id { get; set; }

    public int IssueId { get; set; }
    public virtual Issue Issue { get; set; } = null!;

    public IssueStatus FromStatus { get; set; }

    public IssueStatus ToStatus { get; set; }

    [MaxLength(128)]
    public string? ChangedByUserId { get; set; }
    public virtual ApplicationUser? ChangedByUser { get; set; }

    [MaxLength(100)]
    public string? ChangedByUserName { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [MaxLength(500)]
    public string? Comment { get; set; }
}
