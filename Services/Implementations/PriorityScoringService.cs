using CivicPulse.Models.Entities;
using CivicPulse.Models.Enums;
using CivicPulse.Services.Interfaces;

namespace CivicPulse.Services.Implementations;

public class PriorityScoringService : IPriorityScoringService
{
    public PriorityScoreResult CalculateScore(IssueCategory category, int severity, DateTime createdAt, int upvoteCount)
    {
        // 1. Safety risk: 0 - 40 points
        int baseSafety = Math.Clamp(category?.DefaultSafetyWeight ?? 15, 0, 40);
        int safetyModifier = severity switch
        {
            5 => 5,
            4 => 2,
            _ => 0
        };
        int safetyScore = Math.Min(40, baseSafety + safetyModifier);

        // 2. Issue severity: 0 - 30 points (severity scale 1-5, 6 points per step)
        int clampedSeverity = Math.Clamp(severity, 1, 5);
        int severityScore = Math.Clamp(clampedSeverity * 6, 0, 30);

        // 3. Waiting time: 0 - 20 points (2 points per day, max 20)
        double elapsedDays = Math.Max(0, (DateTime.UtcNow - createdAt).TotalDays);
        int waitingScore = Math.Clamp((int)Math.Floor(elapsedDays * 2), 0, 20);

        // 4. Supporting reports / community votes: 0 - 10 points (2 points per endorsement)
        int supportScore = Math.Clamp(upvoteCount * 2, 0, 10);

        // Capped total
        int totalScore = Math.Clamp(safetyScore + severityScore + waitingScore + supportScore, 0, 100);

        // Priority band classification
        PriorityBand band = totalScore switch
        {
            >= 75 => PriorityBand.Critical,
            >= 50 => PriorityBand.High,
            >= 25 => PriorityBand.Medium,
            _ => PriorityBand.Low
        };

        string explanation = $"Safety Factor: {safetyScore}/40 | Severity Impact: {severityScore}/30 | " +
                             $"Waiting Age ({Math.Round(elapsedDays, 1)}d): {waitingScore}/20 | Community Endorsements ({upvoteCount}): {supportScore}/10";

        return new PriorityScoreResult(totalScore, safetyScore, severityScore, waitingScore, supportScore, band, explanation);
    }

    public void UpdateIssuePriority(Issue issue)
    {
        if (issue == null || issue.Category == null) return;

        var result = CalculateScore(issue.Category, issue.Severity, issue.CreatedAt, issue.UpvoteCount);
        issue.SafetyScore = result.SafetyScore;
        issue.SeverityScore = result.SeverityScore;
        issue.WaitingScore = result.WaitingScore;
        issue.SupportScore = result.SupportScore;
        issue.PriorityScore = result.TotalScore;
        issue.PriorityBand = result.Band;
        issue.UpdatedAt = DateTime.UtcNow;
    }
}
