using CivicPulse.Data;
using CivicPulse.Models.ViewModels;
using CivicPulse.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Controllers;

public class AnalyticsController : Controller
{
    private readonly IAnalyticsService _analyticsService;
    private readonly ApplicationDbContext _context;

    public AnalyticsController(IAnalyticsService analyticsService, ApplicationDbContext context)
    {
        _analyticsService = analyticsService;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var metrics = await _analyticsService.GetOverviewMetricsAsync();
        var hotspots = await _analyticsService.GetAreaHotspotsAsync();
        var matrix = await _analyticsService.GetCategoryAreaMatrixAsync();
        var categoryDist = await _analyticsService.GetCategoryDistributionAsync();
        var trends = await _analyticsService.GetIssueTrendAsync(14);

        var categoryNames = await _context.IssueCategories
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .Select(c => c.Name)
            .ToListAsync();

        var viewModel = new HotspotAnalyticsViewModel
        {
            Metrics = metrics,
            AreaHotspots = hotspots,
            Matrix = matrix,
            CategoryDistribution = categoryDist,
            Trends = trends,
            CategoryNames = categoryNames
        };

        return View(viewModel);
    }
}
