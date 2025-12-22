using System.Collections.Generic;
using DFM.MCP.Core;
using DFM.MCP.Models;
using INFITF;
using MECMOD;
using PARTITF;

namespace DFM.MCP.Catia
{
    public class HighlightAllIssuesCommandHandler : IMcpCommandHandler
    {
        public string CommandType => "HIGHLIGHT_ALL_ISSUES";

        public McpResult Execute(McpCommand command)
        {
            var issues = command.Payload as List<DfmResultItem>;
            if (issues == null || issues.Count == 0)
            {
                return new McpResult
                {
                    Success = false,
                    Message = "No issues to highlight."
                };
            }

            var catia = new CatiaConnector().GetRunningCatia();
            if (catia == null)
            {
                return new McpResult
                {
                    Success = false,
                    Message = "CATIA not running."
                };
            }

            var partDoc = catia.ActiveDocument as PartDocument;
            if (partDoc == null)
            {
                return new McpResult
                {
                    Success = false,
                    Message = "No active CATPart."
                };
            }

            Part part = partDoc.Part;
            Selection sel = partDoc.Selection;
            sel.Clear();

            int highlightedCount = 0;

            foreach (var issue in issues)
            {
                if (string.IsNullOrWhiteSpace(issue.TargetName))
                    continue;

                try
                {
                    // ✅ Fast + robust lookup
                    var obj = part.FindObjectByName(issue.TargetName);
                    if (obj != null)
                    {
                        sel.Add(obj);
                        highlightedCount++;
                    }
                }
                catch
                {
                    // Ignore single failure
                }
            }

            if (sel.Count > 0)
            {
                try
                {
                    // Red color
                    sel.VisProperties.SetRealColor(255, 0, 0, 1);
                }
                catch
                {
                    // Ignore visualization failure
                }
            }

            return new McpResult
            {
                Success = highlightedCount > 0,
                Message = $"Highlighted {highlightedCount} issue(s)."
            };
        }
    }
}
