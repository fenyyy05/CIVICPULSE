using CivicPulse.Models.Entities;
using CivicPulse.Services.Interfaces;

namespace CivicPulse.Models.ViewModels;

public class DashboardViewModel
{
    public OverviewMetricsDto Metrics { get; set; } = new();
    public List<TrendPointDto> Trends { get; set; } = new();
    public List<CategoryDistributionDto> CategoryDistribution { get; set; } = new();
    public PriorityDistributionDto PriorityDistribution { get; set; } = new();
    public List<Issue> NeedsAttentionIssues { get; set; } = new();
    public List<AreaHotspotDto> AreaHotspots { get; set; } = new();
    public List<IssueStatusHistory> RecentActivity { get; set; } = new();

    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string SelectedArea { get; set; } = "All";
    public List<string> AvailableAreas { get; set; } = new();
}

public class HotspotAnalyticsViewModel
{
    public OverviewMetricsDto Metrics { get; set; } = new();
    public List<AreaHotspotDto> AreaHotspots { get; set; } = new();
    public List<CategoryAreaMatrixDto> Matrix { get; set; } = new();
    public List<CategoryDistributionDto> CategoryDistribution { get; set; } = new();
    public List<TrendPointDto> Trends { get; set; } = new();
    public List<string> CategoryNames { get; set; } = new();
}

public class AdminViewModel
{
    public List<ApplicationUser> Users { get; set; } = new();
    public List<IssueCategory> Categories { get; set; } = new();
    public int TotalIssues { get; set; }
    public int TotalUsers { get; set; }
    public int PotentialDuplicatesCount { get; set; }
}

public class ManageCategoryViewModel
{
    public int? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string IconClass { get; set; } = "bi-geo-alt";
    public string BadgeColor { get; set; } = "#14B8A6";
    public int DefaultSafetyWeight { get; set; } = 20;
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; } = 1;
}
