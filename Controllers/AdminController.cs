using CivicPulse.Data;
using CivicPulse.Models.Entities;
using CivicPulse.Models.Enums;
using CivicPulse.Models.ViewModels;
using CivicPulse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Controllers;

[Authorize(Roles = UserRoleNames.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IPriorityScoringService _priorityService;

    public AdminController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IPriorityScoringService priorityService)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _priorityService = priorityService;
    }

    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
        var categories = await _context.IssueCategories.OrderBy(c => c.DisplayOrder).ToListAsync();
        var totalIssues = await _context.Issues.CountAsync();
        var duplicateCount = await _context.Issues.CountAsync(i => i.IsPotentialDuplicate);

        var model = new AdminViewModel
        {
            Users = users,
            Categories = categories,
            TotalIssues = totalIssues,
            TotalUsers = users.Count,
            PotentialDuplicatesCount = duplicateCount
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeUserRole(string userId, string newRole)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();

        // Prevent demoting last admin
        if (user.Email == "admin@civicpulse.org" && newRole != UserRoleNames.Admin)
        {
            TempData["ErrorMessage"] = "Primary administrator cannot be demoted.";
            return RedirectToAction(nameof(Index));
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, newRole);

        user.RoleName = newRole;
        await _userManager.UpdateAsync(user);

        TempData["SuccessMessage"] = $"User {user.FullName} role updated to {newRole}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCategory(ManageCategoryViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            TempData["ErrorMessage"] = "Category name is required.";
            return RedirectToAction(nameof(Index));
        }

        if (model.Id.HasValue && model.Id.Value > 0)
        {
            var cat = await _context.IssueCategories.FindAsync(model.Id.Value);
            if (cat != null)
            {
                cat.Name = model.Name.Trim();
                cat.Description = model.Description?.Trim();
                cat.IconClass = model.IconClass;
                cat.BadgeColor = model.BadgeColor;
                cat.DefaultSafetyWeight = Math.Clamp(model.DefaultSafetyWeight, 0, 40);
                cat.IsActive = model.IsActive;
                cat.DisplayOrder = model.DisplayOrder;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Category '{cat.Name}' updated successfully.";
            }
        }
        else
        {
            var newCat = new IssueCategory
            {
                Name = model.Name.Trim(),
                Description = model.Description?.Trim(),
                IconClass = model.IconClass,
                BadgeColor = model.BadgeColor,
                DefaultSafetyWeight = Math.Clamp(model.DefaultSafetyWeight, 0, 40),
                IsActive = model.IsActive,
                DisplayOrder = model.DisplayOrder
            };
            _context.IssueCategories.Add(newCat);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"New category '{newCat.Name}' created.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SeedDemoReports()
    {
        var admin = await _userManager.FindByEmailAsync("admin@civicpulse.org");
        var citizen = await _userManager.FindByEmailAsync("citizen@civicpulse.org");
        var categories = await _context.IssueCategories.ToListAsync();

        if (categories.Count == 0)
        {
            TempData["ErrorMessage"] = "Please ensure categories exist before generating demonstration data.";
            return RedirectToAction(nameof(Index));
        }

        var sampleLocations = new (string Area, string Address, decimal Lat, decimal Lon)[]
        {
            ("Downtown Core", "120 City Hall Plaza", 40.7129m, -74.0062m),
            ("Westside Arts", "404 Gallery Lane", 40.7185m, -74.0130m),
            ("Riverside District", "890 River Boulevard", 40.7075m, -74.0118m),
            ("North Industrial", "230 Commerce Parkway", 40.7302m, -74.0020m),
            ("East Suburbs", "55 Elmwood Avenue", 40.7170m, -73.9935m),
            ("South Harbor", "10 Marina Pier Road", 40.7030m, -74.0145m)
        };

        var sampleTitles = new (string Title, string Desc, int Severity, int CatIndex)[]
        {
            ("Hazardous sinkhole expanding near bus stop", "Rapidly expanding depression in the road surface adjacent to bus shelter #14.", 5, 0),
            ("Streetlights flickering erratically in school zone", "Frequent power dropouts creating pedestrian hazard during evening hours.", 4, 1),
            ("Ruptured water hydrant gushing across bike lane", "Hydrant valve failed, dumping significant volumes across transit route.", 4, 2),
            ("Illegal construction debris dumped on public pathway", "Over 2 tons of drywall and brick rubble blocking municipal walkway.", 3, 3),
            ("Fallen guardrail on riverbank walkway", "Structural railing dislodged after high wind storm, leaving open drop.", 4, 4),
            ("Pedestrian countdown signal stuck on do not walk", "Pedestrian crossing sequence frozen, forcing pedestrians to cross against blind turns.", 4, 5)
        };

        int count = 0;
        foreach (var (title, desc, severity, catIdx) in sampleTitles)
        {
            var cat = categories[catIdx % categories.Count];
            var loc = sampleLocations[count % sampleLocations.Length];

            var tracking = $"CP-2026-{Random.Shared.Next(2000, 9999)}";
            var issue = new Issue
            {
                TrackingNumber = tracking,
                Title = title,
                Description = desc,
                Category = cat,
                CategoryId = cat.Id,
                Severity = severity,
                Status = IssueStatus.Submitted,
                AreaName = loc.Area,
                Address = loc.Address,
                Latitude = loc.Lat,
                Longitude = loc.Lon,
                Reporter = citizen,
                ReporterName = citizen?.FullName ?? "Community Reporter",
                CreatedAt = DateTime.UtcNow.AddHours(-Random.Shared.Next(1, 48)),
                UpvoteCount = Random.Shared.Next(1, 4)
            };

            _priorityService.UpdateIssuePriority(issue);

            issue.StatusHistories.Add(new IssueStatusHistory
            {
                FromStatus = IssueStatus.Submitted,
                ToStatus = IssueStatus.Submitted,
                ChangedByUser = admin,
                ChangedByUserName = admin?.FullName ?? "Admin Seeder",
                Timestamp = issue.CreatedAt,
                Comment = "Live demonstration report intake recorded."
            });

            _context.Issues.Add(issue);
            count++;
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Generated {count} fresh demonstration civic reports across the city!";
        return RedirectToAction(nameof(Index));
    }
}
