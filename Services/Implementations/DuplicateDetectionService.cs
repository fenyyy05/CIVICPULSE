using CivicPulse.Data;
using CivicPulse.Models.Enums;
using CivicPulse.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Services.Implementations;

public class DuplicateDetectionService : IDuplicateDetectionService
{
    private readonly ApplicationDbContext _context;
    private const double MaxDistanceMeters = 200.0;

    public DuplicateDetectionService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DuplicateDetectionResult> CheckForDuplicateAsync(
        int categoryId,
        decimal latitude,
        decimal longitude,
        string title,
        int? currentIssueId = null)
    {
        // Query unresolved issues in the system
        var query = _context.Issues
            .AsNoTracking()
            .Where(i => i.Status != IssueStatus.Resolved && i.Status != IssueStatus.Rejected);

        if (currentIssueId.HasValue)
        {
            query = query.Where(i => i.Id != currentIssueId.Value);
        }

        var candidates = await query
            .Select(i => new
            {
                i.Id,
                i.TrackingNumber,
                i.CategoryId,
                i.Title,
                i.Latitude,
                i.Longitude
            })
            .ToListAsync();

        double lat1 = (double)latitude;
        double lon1 = (double)longitude;

        foreach (var c in candidates)
        {
            double dist = CalculateHaversineDistanceMeters(lat1, lon1, (double)c.Latitude, (double)c.Longitude);
            double similarity = CalculateWordSimilarity(title, c.Title);

            bool isSameCategory = c.CategoryId == categoryId;

            // Duplicate trigger: within 200m and either same category or strong text similarity
            if (dist <= MaxDistanceMeters && (isSameCategory || similarity >= 0.40))
            {
                string reason = isSameCategory
                    ? $"Found matching issue #{c.TrackingNumber} within {Math.Round(dist, 0)}m in the same category."
                    : $"Found related issue #{c.TrackingNumber} within {Math.Round(dist, 0)}m with similar report title.";

                return new DuplicateDetectionResult(
                    IsPotentialDuplicate: true,
                    DuplicateOfIssueId: c.Id,
                    DistanceMeters: Math.Round(dist, 1),
                    TextSimilarityScore: Math.Round(similarity, 2),
                    Reason: reason
                );
            }
        }

        return new DuplicateDetectionResult(
            IsPotentialDuplicate: false,
            DuplicateOfIssueId: null,
            DistanceMeters: null,
            TextSimilarityScore: 0.0,
            Reason: "No nearby duplicate reports found."
        );
    }

    private static double CalculateHaversineDistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000; // Earth radius in meters
        double dLat = ToRadians(lat2 - lat1);
        double dLon = ToRadians(lon2 - lon1);

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;

    private static double CalculateWordSimilarity(string text1, string text2)
    {
        if (string.IsNullOrWhiteSpace(text1) || string.IsNullOrWhiteSpace(text2)) return 0.0;

        char[] sep = [' ', ',', '.', '-', '!', '?', ';', ':'];
        var words1 = text1.ToLowerInvariant()
            .Split(sep, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(w => w.Length > 2)
            .ToHashSet();

        var words2 = text2.ToLowerInvariant()
            .Split(sep, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(w => w.Length > 2)
            .ToHashSet();

        if (words1.Count == 0 || words2.Count == 0) return 0.0;

        int intersection = words1.Count(w => words2.Contains(w));
        int union = words1.Union(words2).Count();

        return (double)intersection / union;
    }
}
