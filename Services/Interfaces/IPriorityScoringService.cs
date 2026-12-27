using CivicPulse.Models.Entities;
using CivicPulse.Models.Enums;

namespace CivicPulse.Services.Interfaces;

public record PriorityScoreResult(
    int TotalScore,
    int SafetyScore,
    int SeverityScore,
    int WaitingScore,
    int SupportScore,
    PriorityBand Band,
    string Explanation
);

public interface IPriorityScoringService
{
    PriorityScoreResult CalculateScore(IssueCategory category, int severity, DateTime createdAt, int upvoteCount);
    void UpdateIssuePriority(Issue issue);
}
