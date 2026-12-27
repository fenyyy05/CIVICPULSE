using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CivicPulse.Models.Enums;

namespace CivicPulse.Models.Entities;

public class Issue
{
    public int Id { get; set; }

    [Required]
    [MaxLength(20)]
    public string TrackingNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public virtual IssueCategory Category { get; set; } = null!;

    /// <summary>
    /// User reported severity: 1 (Minor) to 5 (Critical Emergency)
    /// </summary>
    [Range(1, 5)]
    public int Severity { get; set; } = 3;

    public IssueStatus Status { get; set; } = IssueStatus.Submitted;

    // --- Priority Engine Scores (0 to 100 Total) ---
    [Range(0, 100)]
    public int PriorityScore { get; set; } = 0;

    [Range(0, 40)]
    public int SafetyScore { get; set; } = 0;

    [Range(0, 30)]
    public int SeverityScore { get; set; } = 0;

    [Range(0, 20)]
    public int WaitingScore { get; set; } = 0;

    [Range(0, 10)]
    public int SupportScore { get; set; } = 0;

    public PriorityBand PriorityBand { get; set; } = PriorityBand.Low;

    // --- Location Details ---
    [Required]
    [MaxLength(100)]
    public string AreaName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Address { get; set; }

    [Column(TypeName = "decimal(10, 7)")]
    public decimal Latitude { get; set; }

    [Column(TypeName = "decimal(10, 7)")]
    public decimal Longitude { get; set; }

    // --- Evidence ---
    [MaxLength(255)]
    public string? PhotoPath { get; set; }

    // --- Reporter ---
    [MaxLength(128)]
    public string? ReporterId { get; set; }
    public virtual ApplicationUser? Reporter { get; set; }

    [MaxLength(100)]
    public string? ReporterName { get; set; }

    // --- Staff Assignment ---
    [MaxLength(128)]
    public string? AssignedToUserId { get; set; }
    public virtual ApplicationUser? AssignedToUser { get; set; }

    public DateTime? AssignedAt { get; set; }

    // --- Timestamps ---
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }

    // --- Duplicate Detection ---
    public bool IsPotentialDuplicate { get; set; } = false;
    public int? DuplicateOfIssueId { get; set; }
    public virtual Issue? DuplicateOfIssue { get; set; }

    [MaxLength(255)]
    public string? DuplicateNotes { get; set; }

    // --- Community Support ---
    public int UpvoteCount { get; set; } = 0;

    // --- Navigation ---
    public virtual ICollection<IssueStatusHistory> StatusHistories { get; set; } = new List<IssueStatusHistory>();
    public virtual ICollection<IssueVote> Votes { get; set; } = new List<IssueVote>();
    public virtual ICollection<IssueAssignment> Assignments { get; set; } = new List<IssueAssignment>();
}
