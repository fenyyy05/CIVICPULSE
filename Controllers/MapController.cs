using CivicPulse.Data;
using CivicPulse.Models.Enums;
using CivicPulse.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Controllers;

public class MapController : Controller
{
    private readonly ApplicationDbContext _context;

    public MapController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _context.IssueCategories
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();

        var areas = await _context.Issues
            .Select(i => i.AreaName)
            .Distinct()
            .OrderBy(a => a)
            .ToListAsync();

        ViewBag.Categories = categories;
        ViewBag.Areas = areas;

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> GetMarkers(
        int? categoryId,
        IssueStatus? status,
        PriorityBand? priorityBand,
        string? area)
    {
        var query = _context.Issues
            .AsNoTracking()
            .Include(i => i.Category)
            .AsQueryable();

        if (categoryId.HasValue)
        {
            query = query.Where(i => i.CategoryId == categoryId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(i => i.Status == status.Value);
        }

        if (priorityBand.HasValue)
        {
            query = query.Where(i => i.PriorityBand == priorityBand.Value);
        }

        if (!string.IsNullOrWhiteSpace(area) && area != "All")
        {
            query = query.Where(i => i.AreaName == area);
        }

        var markers = await query
            .Select(i => new IssueMarkerDto
            {
                Id = i.Id,
                TrackingNumber = i.TrackingNumber,
                Title = i.Title,
                CategoryName = i.Category.Name,
                CategoryColor = i.Category.BadgeColor,
                CategoryIcon = i.Category.IconClass,
                Status = i.Status.ToString(),
                PriorityScore = i.PriorityScore,
                PriorityBand = i.PriorityBand.ToString(),
                AreaName = i.AreaName,
                Address = i.Address,
                Latitude = (double)i.Latitude,
                Longitude = (double)i.Longitude,
                PhotoPath = i.PhotoPath,
                CreatedAtFormatted = i.CreatedAt.ToString("MMM dd, yyyy")
            })
            .ToListAsync();

        return Json(markers);
    }
}
