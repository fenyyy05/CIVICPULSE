using CivicPulse.Models.Entities;
using CivicPulse.Models.Enums;
using CivicPulse.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IPriorityScoringService priorityService)
    {
        // Ensure database schema is created
        await context.Database.MigrateAsync();

        // 1. Seed Roles
        string[] roles = [UserRoleNames.Admin, UserRoleNames.Staff, UserRoleNames.Citizen];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Seed Users
        var adminUser = await userManager.FindByEmailAsync("admin@civicpulse.org");
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = "admin@civicpulse.org",
                Email = "admin@civicpulse.org",
                FullName = "Dr. Elena Vance",
                Department = "City Operations Command",
                RoleName = UserRoleNames.Admin,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow.AddMonths(-3)
            };
            await userManager.CreateAsync(adminUser, "Admin@123");
            await userManager.AddToRoleAsync(adminUser, UserRoleNames.Admin);
        }

        var staffUser1 = await userManager.FindByEmailAsync("staff@civicpulse.org");
        if (staffUser1 == null)
        {
            staffUser1 = new ApplicationUser
            {
                UserName = "staff@civicpulse.org",
                Email = "staff@civicpulse.org",
                FullName = "Marcus Thorne",
                Department = "Public Works & Transportation",
                RoleName = UserRoleNames.Staff,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow.AddMonths(-2)
            };
            await userManager.CreateAsync(staffUser1, "Staff@123");
            await userManager.AddToRoleAsync(staffUser1, UserRoleNames.Staff);
        }

        var staffUser2 = await userManager.FindByEmailAsync("sarah.chen@civicpulse.org");
        if (staffUser2 == null)
        {
            staffUser2 = new ApplicationUser
            {
                UserName = "sarah.chen@civicpulse.org",
                Email = "sarah.chen@civicpulse.org",
                FullName = "Sarah Chen",
                Department = "Electrical & Municipal Infrastructure",
                RoleName = UserRoleNames.Staff,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow.AddMonths(-2)
            };
            await userManager.CreateAsync(staffUser2, "Staff@123");
            await userManager.AddToRoleAsync(staffUser2, UserRoleNames.Staff);
        }

        var citizenUser = await userManager.FindByEmailAsync("citizen@civicpulse.org");
        if (citizenUser == null)
        {
            citizenUser = new ApplicationUser
            {
                UserName = "citizen@civicpulse.org",
                Email = "citizen@civicpulse.org",
                FullName = "David Miller",
                Department = "Citizen Advocate",
                RoleName = UserRoleNames.Citizen,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow.AddMonths(-1)
            };
            await userManager.CreateAsync(citizenUser, "Citizen@123");
            await userManager.AddToRoleAsync(citizenUser, UserRoleNames.Citizen);
        }

        // 3. Seed Categories
        if (!await context.IssueCategories.AnyAsync())
        {
            var categories = new List<IssueCategory>
            {
                new() { Name = "Potholes & Road Hazards", Description = "Damaged roadway surfaces, deep craters, and driving hazards.", IconClass = "bi-cone-striped", BadgeColor = "#EF4444", DefaultSafetyWeight = 35, DisplayOrder = 1 },
                new() { Name = "Damaged Streetlights & Power", Description = "Dark streets, exposed electrical wiring, or flickering fixtures.", IconClass = "bi-lightbulb-off", BadgeColor = "#F59E0B", DefaultSafetyWeight = 30, DisplayOrder = 2 },
                new() { Name = "Water Leaks & Pipe Bursts", Description = "Mains leakage, gushing potable water, or low pressure drops.", IconClass = "bi-droplet-half", BadgeColor = "#0284C7", DefaultSafetyWeight = 28, DisplayOrder = 3 },
                new() { Name = "Garbage & Waste Overflow", Description = "Overflowing communal receptacles, illegal dumping, litter.", IconClass = "bi-trash3", BadgeColor = "#10B981", DefaultSafetyWeight = 20, DisplayOrder = 4 },
                new() { Name = "Damaged Public Infrastructure", Description = "Broken benches, damaged railings, cracked sidewalks, walls.", IconClass = "bi-building-slash", BadgeColor = "#8B5CF6", DefaultSafetyWeight = 25, DisplayOrder = 5 },
                new() { Name = "Traffic Signal Malfunction", Description = "Out-of-order stoplights, pedestrian signals, and sign damage.", IconClass = "bi-stoplights", BadgeColor = "#DC2626", DefaultSafetyWeight = 38, DisplayOrder = 6 },
                new() { Name = "Drainage & Storm Flooding", Description = "Clogged catch basins, storm drains, and standing road water.", IconClass = "bi-water", BadgeColor = "#0EA5E9", DefaultSafetyWeight = 32, DisplayOrder = 7 },
                new() { Name = "Parks & Public Spaces", Description = "Overgrown vegetation, broken playground equipment, paths.", IconClass = "bi-tree", BadgeColor = "#059669", DefaultSafetyWeight = 15, DisplayOrder = 8 }
            };

            await context.IssueCategories.AddRangeAsync(categories);
            await context.SaveChangesAsync();
        }

        // 4. Seed Demonstration Issues
        if (!await context.Issues.AnyAsync())
        {
            var categories = await context.IssueCategories.ToListAsync();
            var potholeCat = categories.First(c => c.Name.Contains("Pothole"));
            var lightCat = categories.First(c => c.Name.Contains("Streetlight"));
            var waterCat = categories.First(c => c.Name.Contains("Water"));
            var garbageCat = categories.First(c => c.Name.Contains("Garbage"));
            var signalCat = categories.First(c => c.Name.Contains("Traffic"));
            var drainageCat = categories.First(c => c.Name.Contains("Drainage"));

            var now = DateTime.UtcNow;

            var seedData = new List<Issue>
            {
                new()
                {
                    TrackingNumber = "CP-2026-1001",
                    Title = "Severe crater pothole causing vehicle tire blowouts",
                    Description = "Deep structural pothole on the right southbound lane. Multiple vehicles have suffered blown tires and bent rims during morning commute.",
                    Category = potholeCat,
                    Severity = 5,
                    Status = IssueStatus.InProgress,
                    AreaName = "Downtown Core",
                    Address = "Corner of 4th Ave & Market St",
                    Latitude = 40.7128m,
                    Longitude = -74.0060m,
                    Reporter = citizenUser,
                    ReporterName = "David Miller",
                    AssignedToUser = staffUser1,
                    AssignedAt = now.AddDays(-2),
                    CreatedAt = now.AddDays(-5),
                    UpvoteCount = 4
                },
                new()
                {
                    TrackingNumber = "CP-2026-1002",
                    Title = "Traffic signal blackout at busy 4-way intersection",
                    Description = "The signal controller is completely unpowered. Traffic is severely backed up and crosswalk pedestrians are in danger.",
                    Category = signalCat,
                    Severity = 5,
                    Status = IssueStatus.Assigned,
                    AreaName = "Downtown Core",
                    Address = "Broadway & Pine St Crossing",
                    Latitude = 40.7145m,
                    Longitude = -74.0082m,
                    Reporter = citizenUser,
                    ReporterName = "David Miller",
                    AssignedToUser = staffUser2,
                    AssignedAt = now.AddHours(-12),
                    CreatedAt = now.AddDays(-1),
                    UpvoteCount = 5
                },
                new()
                {
                    TrackingNumber = "CP-2026-1003",
                    Title = "Major water main rupture flooding pedestrian walkway",
                    Description = "High pressure water main leak lifting sidewalk slabs and flowing into ground-level store entrances.",
                    Category = waterCat,
                    Severity = 4,
                    Status = IssueStatus.Verified,
                    AreaName = "Riverside District",
                    Address = "742 Waterfront Promenade",
                    Latitude = 40.7061m,
                    Longitude = -74.0110m,
                    Reporter = citizenUser,
                    ReporterName = "David Miller",
                    CreatedAt = now.AddDays(-3),
                    UpvoteCount = 3
                },
                new()
                {
                    TrackingNumber = "CP-2026-1004",
                    Title = "Clogged storm drain causing severe road flooding during rain",
                    Description = "Catch basin is packed solid with leaves and construction sediment. 8 inches of water accumulates during light rain.",
                    Category = drainageCat,
                    Severity = 4,
                    Status = IssueStatus.Submitted,
                    AreaName = "Westside Arts",
                    Address = "112 Hudson Street",
                    Latitude = 40.7200m,
                    Longitude = -74.0125m,
                    Reporter = citizenUser,
                    ReporterName = "David Miller",
                    CreatedAt = now.AddDays(-4),
                    UpvoteCount = 2
                },
                new()
                {
                    TrackingNumber = "CP-2026-1005",
                    Title = "Row of streetlights dead near elementary school zone",
                    Description = "Five consecutive lampposts are dark creating a safety blindspot for students and evening walkers.",
                    Category = lightCat,
                    Severity = 3,
                    Status = IssueStatus.InProgress,
                    AreaName = "East Suburbs",
                    Address = "Maplewood Ave & 8th St",
                    Latitude = 40.7180m,
                    Longitude = -73.9920m,
                    Reporter = citizenUser,
                    ReporterName = "David Miller",
                    AssignedToUser = staffUser2,
                    AssignedAt = now.AddDays(-3),
                    CreatedAt = now.AddDays(-7),
                    UpvoteCount = 3
                },
                new()
                {
                    TrackingNumber = "CP-2026-1006",
                    Title = "Commercial garbage bin overflow attracting pests",
                    Description = "Three communal waste dumpsters overflowing onto alley sidewalk for over a week.",
                    Category = garbageCat,
                    Severity = 2,
                    Status = IssueStatus.Resolved,
                    AreaName = "North Industrial",
                    Address = "500 Logistics Way",
                    Latitude = 40.7310m,
                    Longitude = -74.0010m,
                    Reporter = citizenUser,
                    ReporterName = "David Miller",
                    AssignedToUser = staffUser1,
                    AssignedAt = now.AddDays(-8),
                    CreatedAt = now.AddDays(-10),
                    ResolvedAt = now.AddDays(-2),
                    UpvoteCount = 1
                },
                new()
                {
                    TrackingNumber = "CP-2026-1007",
                    Title = "Pothole developing on 4th Ave near Market St",
                    Description = "Rough asphalt patch breaking open right near the 4th Ave & Market intersection.",
                    Category = potholeCat,
                    Severity = 3,
                    Status = IssueStatus.Submitted,
                    AreaName = "Downtown Core",
                    Address = "4th Ave & Market St (East Corner)",
                    Latitude = 40.7130m,
                    Longitude = -74.0058m,
                    Reporter = citizenUser,
                    ReporterName = "David Miller",
                    CreatedAt = now.AddHours(-18),
                    IsPotentialDuplicate = true,
                    DuplicateNotes = "Proximity duplicate candidate to #CP-2026-1001 (within 25m)",
                    UpvoteCount = 1
                },
                new()
                {
                    TrackingNumber = "CP-2026-1008",
                    Title = "Shattered glass on playground slide in Central Park",
                    Description = "Broken bottles scattered across the main children's slide and surrounding mulch.",
                    Category = categories.First(c => c.Name.Contains("Parks")),
                    Severity = 4,
                    Status = IssueStatus.Resolved,
                    AreaName = "Riverside District",
                    Address = "Riverside Community Park",
                    Latitude = 40.7095m,
                    Longitude = -74.0150m,
                    Reporter = citizenUser,
                    ReporterName = "David Miller",
                    AssignedToUser = staffUser1,
                    AssignedAt = now.AddDays(-4),
                    CreatedAt = now.AddDays(-5),
                    ResolvedAt = now.AddDays(-3),
                    UpvoteCount = 2
                }
            };

            foreach (var issue in seedData)
            {
                priorityService.UpdateIssuePriority(issue);

                // Add initial history
                issue.StatusHistories.Add(new IssueStatusHistory
                {
                    FromStatus = IssueStatus.Submitted,
                    ToStatus = issue.Status,
                    ChangedByUser = adminUser,
                    ChangedByUserName = adminUser.FullName,
                    Timestamp = issue.CreatedAt,
                    Comment = "Initial report intake and automatic priority assessment."
                });

                if (issue.Status == IssueStatus.Resolved)
                {
                    issue.StatusHistories.Add(new IssueStatusHistory
                    {
                        FromStatus = IssueStatus.InProgress,
                        ToStatus = IssueStatus.Resolved,
                        ChangedByUser = staffUser1,
                        ChangedByUserName = staffUser1.FullName,
                        Timestamp = issue.ResolvedAt ?? now,
                        Comment = "Field dispatch completed and site inspected. Issue resolved."
                    });
                }
            }

            await context.Issues.AddRangeAsync(seedData);
            await context.SaveChangesAsync();
        }
    }
}
