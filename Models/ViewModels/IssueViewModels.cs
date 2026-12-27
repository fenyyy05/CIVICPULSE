using System.ComponentModel.DataAnnotations;
using CivicPulse.Models.Entities;
using CivicPulse.Models.Enums;
using CivicPulse.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CivicPulse.Models.ViewModels;

public class IssueCreateViewModel
{
    [Required(ErrorMessage = "Please provide a concise issue title.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "Title must be between 5 and 150 characters.")]
    [Display(Name = "Issue Headline")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please describe the problem and potential hazards.")]
    [StringLength(2000, MinimumLength = 15, ErrorMessage = "Description must provide at least 15 characters.")]
    [Display(Name = "Detailed Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Please select an estimated severity level.")]
    [Range(1, 5, ErrorMessage = "Severity must be between 1 (Low) and 5 (Emergency).")]
    [Display(Name = "Severity Level")]
    public int Severity { get; set; } = 3;

    [Required(ErrorMessage = "Please specify the area, ward, or neighborhood.")]
    [StringLength(100, ErrorMessage = "Area name cannot exceed 100 characters.")]
    [Display(Name = "City Area / Neighborhood")]
    public string AreaName { get; set; } = string.Empty;

    [MaxLength(200)]
    [Display(Name = "Street Address / Landmark (Optional)")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Latitude is required. Click the map to pinpoint location.")]
    [Display(Name = "Latitude")]
    public decimal Latitude { get; set; } = 40.7128m;

    [Required(ErrorMessage = "Longitude is required. Click the map to pinpoint location.")]
    [Display(Name = "Longitude")]
    public decimal Longitude { get; set; } = -74.0060m;

    [Display(Name = "Attach Photo / Visual Evidence (JPG, PNG, WebP < 5MB)")]
    public IFormFile? Photo { get; set; }

    [MaxLength(100)]
    [Display(Name = "Your Name (Optional if registered)")]
    public string? ReporterName { get; set; }

    // Dropdown helpers
    public List<SelectListItem> AvailableCategories { get; set; } = new();
}

public class IssueEditViewModel
{
    public int Id { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 5)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000, MinimumLength = 15)]
    public string Description { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public int Severity { get; set; }
    public string AreaName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public string? CurrentPhotoPath { get; set; }
    public IFormFile? NewPhoto { get; set; }

    public List<SelectListItem> AvailableCategories { get; set; } = new();
}

public class IssueDetailsViewModel
{
    public Issue Issue { get; set; } = null!;
    public PriorityScoreResult ScoreBreakdown { get; set; } = null!;
    public List<IssueStatusHistory> StatusTimeline { get; set; } = new();
    public bool HasUserVoted { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public bool CanManageStatus { get; set; }
    public bool CanAssignStaff { get; set; }
    public List<SelectListItem> AvailableStaff { get; set; } = new();
    public DuplicateDetectionResult? DuplicateInfo { get; set; }
}

public class IssueFilterViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public IssueStatus? Status { get; set; }
    public PriorityBand? PriorityBand { get; set; }
    public string? AreaName { get; set; }
    public string SortBy { get; set; } = "priority_desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);

    public List<Issue> Issues { get; set; } = new();
    public List<SelectListItem> Categories { get; set; } = new();
    public List<string> Areas { get; set; } = new();
}

public class ChangeStatusViewModel
{
    public int IssueId { get; set; }
    public IssueStatus NewStatus { get; set; }
    public string? Comment { get; set; }
}

public class AssignStaffViewModel
{
    public int IssueId { get; set; }
    public string StaffUserId { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class IssueMarkerDto
{
    public int Id { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryColor { get; set; } = string.Empty;
    public string CategoryIcon { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int PriorityScore { get; set; }
    public string PriorityBand { get; set; } = string.Empty;
    public string AreaName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? PhotoPath { get; set; }
    public string CreatedAtFormatted { get; set; } = string.Empty;
}
