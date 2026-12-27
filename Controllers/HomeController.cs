using System.Diagnostics;
using CivicPulse.Data;
using CivicPulse.Models;
using CivicPulse.Models.Entities;
using CivicPulse.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IAnalyticsService _analyticsService;

    public HomeController(ApplicationDbContext context, IAnalyticsService analyticsService)
    {
        _context = context;
        _analyticsService = analyticsService;
    }

    public async Task<IActionResult> Index()
    {
        var metrics = await _analyticsService.GetOverviewMetricsAsync();
        var categories = await _context.IssueCategories
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .Take(6)
            .ToListAsync();

        var recentIssues = await _context.Issues
            .AsNoTracking()
            .Include(i => i.Category)
            .OrderByDescending(i => i.CreatedAt)
            .Take(4)
            .ToListAsync();

        ViewBag.Metrics = metrics;
        ViewBag.Categories = categories;
        ViewBag.RecentIssues = recentIssues;

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
