using System.ComponentModel.DataAnnotations;

namespace CivicPulse.Models.Entities;

public class IssueVote
{
    public int Id { get; set; }

    public int IssueId { get; set; }
    public virtual Issue Issue { get; set; } = null!;

    [MaxLength(128)]
    public string? UserId { get; set; }
    public virtual ApplicationUser? User { get; set; }

    [MaxLength(64)]
    public string? IpAddress { get; set; }

    public DateTime VotedAt { get; set; } = DateTime.UtcNow;
}
