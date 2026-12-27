using System.ComponentModel.DataAnnotations;

namespace CivicPulse.Models.Entities;

public class IssueCategory
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(50)]
    public string IconClass { get; set; } = "bi-geo-alt";

    [Required]
    [MaxLength(20)]
    public string BadgeColor { get; set; } = "#14B8A6";

    /// <summary>
    /// Base safety risk factor (0 to 40 points)
    /// </summary>
    [Range(0, 40)]
    public int DefaultSafetyWeight { get; set; } = 20;

    public bool IsActive { get; set; } = true;

    public int DisplayOrder { get; set; } = 0;

    public virtual ICollection<Issue> Issues { get; set; } = new List<Issue>();
}
