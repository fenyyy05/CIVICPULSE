using CivicPulse.Data;
using CivicPulse.Models.ViewModels;
using CivicPulse.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Controllers;

public class DashboardController : Controller
{
    private readonly IAnalyticsService _analyticsService;
    private readonly ApplicationDbContext _context;

    public DashboardController(IAnalyticsService analyticsService, ApplicationDbContext context)
    {
        _analyticsService = analyticsService;
        _context = context;
    }

    public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, string area = "All")
    {
        var metrics = await _analyticsService.GetOverviewMetricsAsync(fromDate, toDate);
        var trends = await _analyticsService.GetIssueTrendAsync(14);
        var categoryDistribution = await _analyticsService.GetCategoryDistributionAsync();
        var priorityDistribution = await _analyticsService.GetPriorityDistributionAsync();
        var needsAttention = await _analyticsService.GetNeedsAttentionIssuesAsync(6);
        var hotspots = await _analyticsService.GetAreaHotspotsAsync();
        var recentActivity = await _analyticsService.GetRecentActivityAsync(8);

        var areas = await _context.Issues
            .Select(i => i.AreaName)
            .Distinct()
            .OrderBy(a => a)
            .ToListAsync();

        var viewModel = new DashboardViewModel
        {
            Metrics = metrics,
            Trends = trends,
            CategoryDistribution = categoryDistribution,
            PriorityDistribution = priorityDistribution,
            NeedsAttentionIssues = needsAttention,
            AreaHotspots = hotspots,
            RecentActivity = recentActivity,
            FromDate = fromDate,
            ToDate = toDate,
            SelectedArea = area,
            AvailableAreas = areas
        };

        return View(viewModel);
    }
}
