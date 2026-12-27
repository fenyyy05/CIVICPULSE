using CivicPulse.Data;
using CivicPulse.Models.Entities;
using CivicPulse.Models.Enums;
using CivicPulse.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Services.Implementations;

public class AnalyticsService : IAnalyticsService
{
    private readonly ApplicationDbContext _context;

    public AnalyticsService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OverviewMetricsDto> GetOverviewMetricsAsync(DateTime? fromDate = null, DateTime? toDate = null)
    {
        var query = _context.Issues.AsNoTracking().AsQueryable();

        if (fromDate.HasValue)
            query = query.Where(i => i.CreatedAt >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(i => i.CreatedAt <= toDate.Value);

        var total = await query.CountAsync();
        var open = await query.CountAsync(i =>
            i.Status == IssueStatus.Submitted ||
            i.Status == IssueStatus.Verified ||
            i.Status == IssueStatus.Assigned ||
            i.Status == IssueStatus.InProgress);

        var highPriority = await query.CountAsync(i => i.PriorityScore >= 50);
        var resolved = await query.CountAsync(i => i.Status == IssueStatus.Resolved);

        // Average resolution time in days from actual resolved issues
        var resolvedTimes = await query
            .Where(i => i.Status == IssueStatus.Resolved && i.ResolvedAt.HasValue)
            .Select(i => new { i.CreatedAt, ResolvedAt = i.ResolvedAt!.Value })
            .ToListAsync();

        double avgDays = 0;
        if (resolvedTimes.Count > 0)
        {
            avgDays = Math.Round(resolvedTimes.Average(r => (r.ResolvedAt - r.CreatedAt).TotalDays), 1);
            if (avgDays < 0.1) avgDays = 0.5; // Display sensible fractional day
        }

        double rate = total > 0 ? Math.Round((double)resolved / total * 100, 1) : 0;

        return new OverviewMetricsDto
        {
            TotalReports = total,
            OpenIssues = open,
            HighPriorityIssues = highPriority,
            ResolvedIssues = resolved,
            AverageResolutionDays = avgDays,
            ResolutionRate = rate
        };
    }

    public async Task<List<TrendPointDto>> GetIssueTrendAsync(int days = 14)
    {
        var startDate = DateTime.UtcNow.Date.AddDays(-days + 1);

        var issues = await _context.Issues
            .AsNoTracking()
            .Where(i => i.CreatedAt >= startDate)
            .Select(i => new { i.CreatedAt, i.Status, i.ResolvedAt })
            .ToListAsync();

        var trend = new List<TrendPointDto>();

        for (int i = 0; i < days; i++)
        {
            var targetDate = startDate.AddDays(i);
            var nextDate = targetDate.AddDays(1);

            int reported = issues.Count(x => x.CreatedAt >= targetDate && x.CreatedAt < nextDate);
            int resolved = issues.Count(x => x.ResolvedAt.HasValue && x.ResolvedAt.Value >= targetDate && x.ResolvedAt.Value < nextDate);

            trend.Add(new TrendPointDto
            {
                DateLabel = targetDate.ToString("MMM dd"),
                ReportedCount = reported,
                ResolvedCount = resolved
            });
        }

        return trend;
    }

    public async Task<List<CategoryDistributionDto>> GetCategoryDistributionAsync()
    {
        var total = await _context.Issues.CountAsync();
        if (total == 0) return new List<CategoryDistributionDto>();

        var grouped = await _context.Issues
            .AsNoTracking()
            .Include(i => i.Category)
            .GroupBy(i => new { i.Category.Name, i.Category.IconClass, i.Category.BadgeColor })
            .Select(g => new
            {
                CategoryName = g.Key.Name,
                IconClass = g.Key.IconClass,
                ColorHex = g.Key.BadgeColor,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        return grouped.Select(g => new CategoryDistributionDto
        {
            CategoryName = g.CategoryName,
            IconClass = g.IconClass,
            ColorHex = g.ColorHex,
            Count = g.Count,
            Percentage = Math.Round((double)g.Count / total * 100, 1)
        }).ToList();
    }

    public async Task<PriorityDistributionDto> GetPriorityDistributionAsync()
    {
        var issues = await _context.Issues
            .AsNoTracking()
            .Select(i => i.PriorityBand)
            .ToListAsync();

        return new PriorityDistributionDto
        {
            Critical = issues.Count(b => b == PriorityBand.Critical),
            High = issues.Count(b => b == PriorityBand.High),
            Medium = issues.Count(b => b == PriorityBand.Medium),
            Low = issues.Count(b => b == PriorityBand.Low)
        };
    }

    public async Task<List<AreaHotspotDto>> GetAreaHotspotsAsync()
    {
        var overdueCutoff = DateTime.UtcNow.AddDays(-7);

        var issues = await _context.Issues
            .AsNoTracking()
            .Include(i => i.Category)
            .ToListAsync();

        var areas = issues
            .GroupBy(i => string.IsNullOrWhiteSpace(i.AreaName) ? "Unassigned Area" : i.AreaName)
            .Select(g =>
            {
                var total = g.Count();
                var open = g.Count(i => i.Status != IssueStatus.Resolved && i.Status != IssueStatus.Rejected);
                var overdue = g.Count(i => i.Status != IssueStatus.Resolved && i.Status != IssueStatus.Rejected && i.CreatedAt < overdueCutoff);
                var resolved = g.Count(i => i.Status == IssueStatus.Resolved);

                var topCategory = g.GroupBy(i => i.Category?.Name ?? "General")
                    .OrderByDescending(cg => cg.Count())
                    .Select(cg => cg.Key)
                    .FirstOrDefault() ?? "General";

                // Heuristic Hotspot Index
                double hotspotScore = Math.Round((open * 2.0) + (overdue * 3.5) + (total * 0.5), 1);

                return new AreaHotspotDto
                {
                    AreaName = g.Key,
                    TopCategory = topCategory,
                    TotalReports = total,
                    OpenReports = open,
                    OverdueReports = overdue,
                    ResolvedReports = resolved,
                    HotspotScore = hotspotScore
                };
            })
            .OrderByDescending(a => a.HotspotScore)
            .ToList();

        return areas;
    }

    public async Task<List<CategoryAreaMatrixDto>> GetCategoryAreaMatrixAsync()
    {
        var categories = await _context.IssueCategories
            .Where(c => c.IsActive)
            .Select(c => c.Name)
            .ToListAsync();

        var issues = await _context.Issues
            .AsNoTracking()
            .Include(i => i.Category)
            .ToListAsync();

        var matrix = issues
            .GroupBy(i => string.IsNullOrWhiteSpace(i.AreaName) ? "Unassigned Area" : i.AreaName)
            .Select(g =>
            {
                var dict = new Dictionary<string, int>();
                foreach (var cat in categories)
                {
                    dict[cat] = g.Count(i => i.Category?.Name == cat);
                }

                return new CategoryAreaMatrixDto
                {
                    AreaName = g.Key,
                    CategoryCounts = dict,
                    Total = g.Count()
                };
            })
            .OrderByDescending(m => m.Total)
            .ToList();

        return matrix;
    }

    public async Task<List<Issue>> GetNeedsAttentionIssuesAsync(int limit = 6)
    {
        return await _context.Issues
            .AsNoTracking()
            .Include(i => i.Category)
            .Include(i => i.Reporter)
            .Where(i => i.Status != IssueStatus.Resolved && i.Status != IssueStatus.Rejected)
            .OrderByDescending(i => i.PriorityScore)
            .ThenBy(i => i.CreatedAt)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<List<IssueStatusHistory>> GetRecentActivityAsync(int limit = 8)
    {
        return await _context.IssueStatusHistories
            .AsNoTracking()
            .Include(h => h.Issue)
            .Include(h => h.ChangedByUser)
            .OrderByDescending(h => h.Timestamp)
            .Take(limit)
            .ToListAsync();
    }
}
