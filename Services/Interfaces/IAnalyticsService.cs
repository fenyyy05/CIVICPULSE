using CivicPulse.Models.Entities;

namespace CivicPulse.Services.Interfaces;

public class OverviewMetricsDto
{
    public int TotalReports { get; set; }
    public int OpenIssues { get; set; }
    public int HighPriorityIssues { get; set; }
    public int ResolvedIssues { get; set; }
    public double AverageResolutionDays { get; set; }
    public double ResolutionRate { get; set; }
}

public class TrendPointDto
{
    public string DateLabel { get; set; } = string.Empty;
    public int ReportedCount { get; set; }
    public int ResolvedCount { get; set; }
}

public class CategoryDistributionDto
{
    public string CategoryName { get; set; } = string.Empty;
    public string IconClass { get; set; } = string.Empty;
    public string ColorHex { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Percentage { get; set; }
}

public class PriorityDistributionDto
{
    public int Critical { get; set; }
    public int High { get; set; }
    public int Medium { get; set; }
    public int Low { get; set; }
}

public class AreaHotspotDto
{
    public string AreaName { get; set; } = string.Empty;
    public string TopCategory { get; set; } = string.Empty;
    public int TotalReports { get; set; }
    public int OpenReports { get; set; }
    public int OverdueReports { get; set; }
    public int ResolvedReports { get; set; }
    public double HotspotScore { get; set; }
}

public class CategoryAreaMatrixDto
{
    public string AreaName { get; set; } = string.Empty;
    public Dictionary<string, int> CategoryCounts { get; set; } = new();
    public int Total { get; set; }
}

public interface IAnalyticsService
{
    Task<OverviewMetricsDto> GetOverviewMetricsAsync(DateTime? fromDate = null, DateTime? toDate = null);
    Task<List<TrendPointDto>> GetIssueTrendAsync(int days = 14);
    Task<List<CategoryDistributionDto>> GetCategoryDistributionAsync();
    Task<PriorityDistributionDto> GetPriorityDistributionAsync();
    Task<List<AreaHotspotDto>> GetAreaHotspotsAsync();
    Task<List<CategoryAreaMatrixDto>> GetCategoryAreaMatrixAsync();
    Task<List<Issue>> GetNeedsAttentionIssuesAsync(int limit = 6);
    Task<List<IssueStatusHistory>> GetRecentActivityAsync(int limit = 8);
}
