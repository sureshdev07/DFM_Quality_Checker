using System.Collections.Generic;
using System.Linq;
using System.Text;
using DFM.MCP.Models;

namespace DFM.MCP.Analysis
{
    public static class DfmResultFormatter
    {
        public static string FormatHoleDiameterResults(List<DfmResultItem> issues)
        {
            var sb = new StringBuilder();

            sb.AppendLine("Hole Diameter Analysis");
            sb.AppendLine($"Issues Found: {issues.Count}");
            sb.AppendLine();

            if (issues.Count == 0)
            {
                sb.AppendLine("No violations found.");
                return sb.ToString();
            }

            sb.AppendLine("Violations:");

            foreach (var issue in issues)
            {
                sb.AppendLine(
                    $"• {issue.TargetName} → {issue.Message} mm"
                );
            }

            return sb.ToString();
        }
    }
}
