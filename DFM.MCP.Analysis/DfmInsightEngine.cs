using System;
using System.Collections.Generic;
using System.Linq;
using DFM.MCP.Models;

namespace DFM.MCP.Analysis
{
    public class DfmInsightEngine
    {
        public DfmInsightReport GenerateReport(List<DfmResultItem> issues)
        {
            if (issues == null) issues = new List<DfmResultItem>();

            var report = new DfmInsightReport();

            // 1) Rule counts
            report.RuleCounts = issues
                .GroupBy(i => i.RuleName ?? "Unknown")
                .ToDictionary(g => g.Key, g => g.Count());

            // 2) Score calculation (simple, clean)
            // Start with 100 and reduce based on severity and rule type.
            int score = 100;

            foreach (var issue in issues)
            {
                score -= GetPenalty(issue);
            }

            // Clamp score
            if (score < 0) score = 0;
            if (score > 100) score = 100;

            report.Score = score;

            // 3) Risk level
            report.RiskLevel = GetRiskLevel(score);

            // 4) Insights + Suggestions
            BuildInsightsAndSuggestions(report, issues);

            return report;
        }

        private int GetPenalty(DfmResultItem issue)
        {
            // Severity penalty
            int severityPenalty = 0;
            var sev = (issue.Severity ?? "").Trim().ToLowerInvariant();

            if (sev == "error") severityPenalty = 15;
            else if (sev == "warning") severityPenalty = 7;
            else severityPenalty = 3;

            // Rule penalty (extra weight for high impact rules)
            int rulePenalty = 0;
            var rule = (issue.RuleName ?? "").Trim();

            switch (rule)
            {
                case "WallThickness": rulePenalty = 10; break;
                case "HoleLdRatio": rulePenalty = 8; break;
                case "HoleDiameter": rulePenalty = 6; break;
                default: rulePenalty = 4; break;
            }

            return severityPenalty + rulePenalty;
        }

        private string GetRiskLevel(int score)
        {
            if (score >= 85) return "Low";
            if (score >= 65) return "Medium";
            return "High";
        }

        private void BuildInsightsAndSuggestions(DfmInsightReport report, List<DfmResultItem> issues)
        {
            // General summary insight
            if (issues.Count == 0)
            {
                report.Insights.Add("No DFM issues detected for the selected rules.");
                report.Suggestions.Add("You can proceed with the current design for these checks.");
                return;
            }

            report.Insights.Add($"Total issues found: {issues.Count}. Risk Level: {report.RiskLevel}. Score: {report.Score}/100.");

            // Rule-specific insights
            if (report.RuleCounts.ContainsKey("WallThickness"))
            {
                report.Insights.Add("Thin wall regions detected. This may cause warpage, cracking, or weak structural zones.");
                report.Suggestions.Add("Increase wall thickness or add ribs/fillets in thin regions.");
            }

            if (report.RuleCounts.ContainsKey("HoleLdRatio"))
            {
                report.Insights.Add("High hole L/D ratio detected. Deep drilling can cause tool breakage and poor chip evacuation.");
                report.Suggestions.Add("Reduce depth, increase hole diameter, or use stepped drilling / manufacturing note.");
            }

            if (report.RuleCounts.ContainsKey("HoleDiameter"))
            {
                report.Insights.Add("Small hole diameter issues detected. Very small holes increase machining time and tool fragility.");
                report.Suggestions.Add("Increase diameter if functionally possible, or group small holes for special tooling.");
            }

            // Severity-based insight
            int errorCount = issues.Count(i => string.Equals(i.Severity, "Error", StringComparison.OrdinalIgnoreCase));
            if (errorCount > 0)
            {
                report.Insights.Add($"Critical issues (Error): {errorCount}. These should be fixed before release.");
                report.Suggestions.Add("Fix all Error items first, then re-run analysis.");
            }
        }
    }
}
