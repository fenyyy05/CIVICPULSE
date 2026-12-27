using CivicPulse.Models.Entities;

namespace CivicPulse.Services.Interfaces;

public record DuplicateDetectionResult(
    bool IsPotentialDuplicate,
    int? DuplicateOfIssueId,
    double? DistanceMeters,
    double TextSimilarityScore,
    string Reason
);

public interface IDuplicateDetectionService
{
    Task<DuplicateDetectionResult> CheckForDuplicateAsync(
        int categoryId,
        decimal latitude,
        decimal longitude,
        string title,
        int? currentIssueId = null);
}
