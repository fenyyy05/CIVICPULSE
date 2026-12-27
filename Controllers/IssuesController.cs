using System.Security.Claims;
using CivicPulse.Data;
using CivicPulse.Models.Entities;
using CivicPulse.Models.Enums;
using CivicPulse.Models.ViewModels;
using CivicPulse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Controllers;

public class IssuesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IPriorityScoringService _priorityService;
    private readonly IDuplicateDetectionService _duplicateService;
    private readonly IFileStorageService _fileStorageService;
    private readonly UserManager<ApplicationUser> _userManager;

    public IssuesController(
        ApplicationDbContext context,
        IPriorityScoringService priorityService,
        IDuplicateDetectionService duplicateService,
        IFileStorageService fileStorageService,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _priorityService = priorityService;
        _duplicateService = duplicateService;
        _fileStorageService = fileStorageService;
        _userManager = userManager;
    }

    // GET: /Issues
    public async Task<IActionResult> Index(IssueFilterViewModel filter)
    {
        var query = _context.Issues
            .AsNoTracking()
            .Include(i => i.Category)
            .Include(i => i.Reporter)
            .Include(i => i.AssignedToUser)
            .AsQueryable();

        // 1. Text Search
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(i =>
                i.Title.ToLower().Contains(term) ||
                i.TrackingNumber.ToLower().Contains(term) ||
                i.AreaName.ToLower().Contains(term) ||
                (i.Address != null && i.Address.ToLower().Contains(term)));
        }

        // 2. Category Filter
        if (filter.CategoryId.HasValue)
        {
            query = query.Where(i => i.CategoryId == filter.CategoryId.Value);
        }

        // 3. Status Filter
        if (filter.Status.HasValue)
        {
            query = query.Where(i => i.Status == filter.Status.Value);
        }

        // 4. Priority Band Filter
        if (filter.PriorityBand.HasValue)
        {
            query = query.Where(i => i.PriorityBand == filter.PriorityBand.Value);
        }

        // 5. Area Filter
        if (!string.IsNullOrWhiteSpace(filter.AreaName) && filter.AreaName != "All")
        {
            query = query.Where(i => i.AreaName == filter.AreaName);
        }

        // 6. Sorting
        query = filter.SortBy switch
        {
            "priority_desc" => query.OrderByDescending(i => i.PriorityScore).ThenByDescending(i => i.CreatedAt),
            "priority_asc" => query.OrderBy(i => i.PriorityScore).ThenByDescending(i => i.CreatedAt),
            "date_desc" => query.OrderByDescending(i => i.CreatedAt),
            "date_asc" => query.OrderBy(i => i.CreatedAt),
            "severity_desc" => query.OrderByDescending(i => i.Severity).ThenByDescending(i => i.PriorityScore),
            _ => query.OrderByDescending(i => i.PriorityScore)
        };

        filter.TotalCount = await query.CountAsync();

        // 7. Pagination
        int page = Math.Max(1, filter.Page);
        int pageSize = Math.Clamp(filter.PageSize, 5, 50);

        filter.Issues = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Populate dropdown options
        var categories = await _context.IssueCategories.Where(c => c.IsActive).OrderBy(c => c.DisplayOrder).ToListAsync();
        filter.Categories = categories.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();

        var areas = await _context.Issues.Select(i => i.AreaName).Distinct().OrderBy(a => a).ToListAsync();
        filter.Areas = areas;

        return View(filter);
    }

    // GET: /Issues/Create
    public async Task<IActionResult> Create()
    {
        var model = new IssueCreateViewModel
        {
            AvailableCategories = await GetCategorySelectListAsync(),
            Latitude = 40.7128m,
            Longitude = -74.0060m,
            AreaName = "Downtown Core"
        };

        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                model.ReporterName = user.FullName;
            }
        }

        return View(model);
    }

    // POST: /Issues/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(IssueCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.AvailableCategories = await GetCategorySelectListAsync();
            return View(model);
        }

        var category = await _context.IssueCategories.FindAsync(model.CategoryId);
        if (category == null)
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Selected category is invalid.");
            model.AvailableCategories = await GetCategorySelectListAsync();
            return View(model);
        }

        // 1. Safe photo upload if provided
        string? photoPath = null;
        if (model.Photo != null && model.Photo.Length > 0)
        {
            var uploadResult = await _fileStorageService.SavePhotoAsync(model.Photo);
            if (!uploadResult.IsSuccess)
            {
                ModelState.AddModelError(nameof(model.Photo), uploadResult.ErrorMessage ?? "Error uploading photo.");
                model.AvailableCategories = await GetCategorySelectListAsync();
                return View(model);
            }
            photoPath = uploadResult.RelativeFilePath;
        }

        // 2. Generate tracking number (CP-YEAR-RANDOM)
        var trackingNumber = $"CP-{DateTime.UtcNow.Year}-{Random.Shared.Next(1000, 9999)}";
        while (await _context.Issues.AnyAsync(i => i.TrackingNumber == trackingNumber))
        {
            trackingNumber = $"CP-{DateTime.UtcNow.Year}-{Random.Shared.Next(1000, 9999)}";
        }

        // 3. User association
        ApplicationUser? currentUser = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            currentUser = await _userManager.GetUserAsync(User);
        }

        // 4. Duplicate Check
        var dupResult = await _duplicateService.CheckForDuplicateAsync(
            model.CategoryId,
            model.Latitude,
            model.Longitude,
            model.Title);

        // 5. Construct Issue entity
        var issue = new Issue
        {
            TrackingNumber = trackingNumber,
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            CategoryId = model.CategoryId,
            Category = category,
            Severity = model.Severity,
            Status = IssueStatus.Submitted,
            AreaName = model.AreaName.Trim(),
            Address = model.Address?.Trim(),
            Latitude = model.Latitude,
            Longitude = model.Longitude,
            PhotoPath = photoPath,
            ReporterId = currentUser?.Id,
            Reporter = currentUser,
            ReporterName = currentUser?.FullName ?? model.ReporterName ?? "Civic Contributor",
            CreatedAt = DateTime.UtcNow,
            IsPotentialDuplicate = dupResult.IsPotentialDuplicate,
            DuplicateOfIssueId = dupResult.DuplicateOfIssueId,
            DuplicateNotes = dupResult.IsPotentialDuplicate ? dupResult.Reason : null,
            UpvoteCount = 0
        };

        // 6. Run Priority Scoring Engine
        _priorityService.UpdateIssuePriority(issue);

        // 7. Initial Status Audit Log
        issue.StatusHistories.Add(new IssueStatusHistory
        {
            FromStatus = IssueStatus.Submitted,
            ToStatus = IssueStatus.Submitted,
            ChangedByUser = currentUser,
            ChangedByUserName = currentUser?.FullName ?? "System Intake",
            Timestamp = DateTime.UtcNow,
            Comment = dupResult.IsPotentialDuplicate
                ? $"Report submitted. Duplicate alert: {dupResult.Reason}"
                : "Civic report received and intake verified."
        });

        _context.Issues.Add(issue);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Your issue has been reported successfully! Tracking Number: {issue.TrackingNumber}";
        return RedirectToAction(nameof(Details), new { id = issue.Id });
    }

    // GET: /Issues/Details/{id}
    public async Task<IActionResult> Details(int id)
    {
        var issue = await _context.Issues
            .Include(i => i.Category)
            .Include(i => i.Reporter)
            .Include(i => i.AssignedToUser)
            .Include(i => i.DuplicateOfIssue)
            .Include(i => i.StatusHistories.OrderByDescending(h => h.Timestamp))
                .ThenInclude(h => h.ChangedByUser)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (issue == null)
        {
            return NotFound();
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool isAdmin = User.IsInRole(UserRoleNames.Admin);
        bool isStaff = User.IsInRole(UserRoleNames.Staff);
        bool isOwner = currentUserId != null && issue.ReporterId == currentUserId;

        bool hasVoted = false;
        if (currentUserId != null)
        {
            hasVoted = await _context.IssueVotes.AnyAsync(v => v.IssueId == id && v.UserId == currentUserId);
        }

        var scoreBreakdown = _priorityService.CalculateScore(
            issue.Category,
            issue.Severity,
            issue.CreatedAt,
            issue.UpvoteCount);

        var staffUsers = await _userManager.GetUsersInRoleAsync(UserRoleNames.Staff);
        var staffSelectList = staffUsers.Select(s => new SelectListItem($"{s.FullName} ({s.Department ?? "Operations"})", s.Id)).ToList();

        DuplicateDetectionResult? dupInfo = null;
        if (issue.IsPotentialDuplicate && issue.DuplicateOfIssueId.HasValue)
        {
            dupInfo = new DuplicateDetectionResult(
                true,
                issue.DuplicateOfIssueId,
                null,
                0,
                issue.DuplicateNotes ?? "Potential duplicate identified by spatial-lexical engine."
            );
        }

        var model = new IssueDetailsViewModel
        {
            Issue = issue,
            ScoreBreakdown = scoreBreakdown,
            StatusTimeline = issue.StatusHistories.OrderBy(h => h.Timestamp).ToList(),
            HasUserVoted = hasVoted,
            CanEdit = (isOwner && issue.Status == IssueStatus.Submitted) || isAdmin,
            CanDelete = isAdmin || (isOwner && issue.Status == IssueStatus.Submitted),
            CanManageStatus = isAdmin || isStaff,
            CanAssignStaff = isAdmin || isStaff,
            AvailableStaff = staffSelectList,
            DuplicateInfo = dupInfo
        };

        return View(model);
    }

    // POST: /Issues/Vote/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Vote(int id)
    {
        var issue = await _context.Issues
            .Include(i => i.Category)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (issue == null) return NotFound();

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (currentUserId == null)
        {
            TempData["ErrorMessage"] = "Please sign in to endorse civic reports.";
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Details", new { id }) });
        }

        bool alreadyVoted = await _context.IssueVotes.AnyAsync(v => v.IssueId == id && v.UserId == currentUserId);
        if (alreadyVoted)
        {
            TempData["InfoMessage"] = "You have already endorsed this civic report.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Add vote
        var vote = new IssueVote
        {
            IssueId = id,
            UserId = currentUserId,
            VotedAt = DateTime.UtcNow,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
        };

        _context.IssueVotes.Add(vote);
        issue.UpvoteCount++;

        // Recalculate priority score with new endorsement
        _priorityService.UpdateIssuePriority(issue);

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Thank you! Your endorsement has been recorded and increased the issue's priority score.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Issues/UpdateStatus
    [HttpPost]
    [Authorize(Roles = "Admin,Staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(ChangeStatusViewModel model)
    {
        var issue = await _context.Issues
            .Include(i => i.Category)
            .FirstOrDefaultAsync(i => i.Id == model.IssueId);

        if (issue == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        var oldStatus = issue.Status;
        issue.Status = model.NewStatus;
        issue.UpdatedAt = DateTime.UtcNow;

        if (model.NewStatus == IssueStatus.Resolved)
        {
            issue.ResolvedAt = DateTime.UtcNow;
        }

        // Log transition in audit trail
        var history = new IssueStatusHistory
        {
            IssueId = issue.Id,
            FromStatus = oldStatus,
            ToStatus = model.NewStatus,
            ChangedByUser = currentUser,
            ChangedByUserName = currentUser?.FullName ?? "Operations Team",
            Timestamp = DateTime.UtcNow,
            Comment = string.IsNullOrWhiteSpace(model.Comment) 
                ? $"Status transitioned from {oldStatus} to {model.NewStatus}." 
                : model.Comment.Trim()
        };

        _context.IssueStatusHistories.Add(history);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Issue #{issue.TrackingNumber} status updated to {model.NewStatus}.";
        return RedirectToAction(nameof(Details), new { id = issue.Id });
    }

    // POST: /Issues/AssignStaff
    [HttpPost]
    [Authorize(Roles = "Admin,Staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignStaff(AssignStaffViewModel model)
    {
        var issue = await _context.Issues.FindAsync(model.IssueId);
        if (issue == null) return NotFound();

        var staffUser = await _userManager.FindByIdAsync(model.StaffUserId);
        if (staffUser == null)
        {
            TempData["ErrorMessage"] = "Staff member not found.";
            return RedirectToAction(nameof(Details), new { id = model.IssueId });
        }

        var currentUser = await _userManager.GetUserAsync(User);

        issue.AssignedToUserId = staffUser.Id;
        issue.AssignedAt = DateTime.UtcNow;

        if (issue.Status == IssueStatus.Submitted || issue.Status == IssueStatus.Verified)
        {
            issue.Status = IssueStatus.Assigned;
        }

        // Record assignment
        var assignment = new IssueAssignment
        {
            IssueId = issue.Id,
            AssignedToUserId = staffUser.Id,
            AssignedByUserId = currentUser?.Id,
            AssignedAt = DateTime.UtcNow,
            Notes = model.Notes
        };
        _context.IssueAssignments.Add(assignment);

        // Record history
        _context.IssueStatusHistories.Add(new IssueStatusHistory
        {
            IssueId = issue.Id,
            FromStatus = issue.Status,
            ToStatus = issue.Status,
            ChangedByUser = currentUser,
            ChangedByUserName = currentUser?.FullName,
            Timestamp = DateTime.UtcNow,
            Comment = $"Assigned to {staffUser.FullName} ({staffUser.Department ?? "Staff"}). {model.Notes}".Trim()
        });

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Issue #{issue.TrackingNumber} assigned to {staffUser.FullName}.";
        return RedirectToAction(nameof(Details), new { id = issue.Id });
    }

    // GET: /Issues/MyReports
    [Authorize]
    public async Task<IActionResult> MyReports()
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var issues = await _context.Issues
            .AsNoTracking()
            .Include(i => i.Category)
            .Where(i => i.ReporterId == currentUserId)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

        return View(issues);
    }

    // POST: /Issues/Delete/{id}
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var issue = await _context.Issues.FindAsync(id);
        if (issue == null) return NotFound();

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool isAdmin = User.IsInRole(UserRoleNames.Admin);
        bool isOwner = issue.ReporterId == currentUserId && issue.Status == IssueStatus.Submitted;

        if (!isAdmin && !isOwner)
        {
            return Forbid();
        }

        // Delete photo if exists
        _fileStorageService.DeletePhoto(issue.PhotoPath);

        _context.Issues.Remove(issue);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Issue #{issue.TrackingNumber} deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> GetCategorySelectListAsync()
    {
        var categories = await _context.IssueCategories
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();

        return categories.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();
    }
}
