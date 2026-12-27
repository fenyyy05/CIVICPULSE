using System.ComponentModel.DataAnnotations;

namespace CivicPulse.Models.Entities;

public class IssueAssignment
{
    public int Id { get; set; }

    public int IssueId { get; set; }
    public virtual Issue Issue { get; set; } = null!;

    [MaxLength(128)]
    public string AssignedToUserId { get; set; } = string.Empty;
    public virtual ApplicationUser AssignedToUser { get; set; } = null!;

    [MaxLength(128)]
    public string? AssignedByUserId { get; set; }
    public virtual ApplicationUser? AssignedByUser { get; set; }

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(500)]
    public string? Notes { get; set; }
}
