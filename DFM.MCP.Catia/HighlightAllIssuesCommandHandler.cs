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

            var part = partDoc.Part;
            var bodies = part.Bodies;
            if (bodies == null || bodies.Count == 0)
            {
                return new McpResult
                {
                    Success = false,
                    Message = "No bodies found."
                };
            }

            var mainBody = bodies.Item(1);
            var shapes = mainBody.Shapes;

            var sel = partDoc.Selection;
            sel.Clear();

            foreach (var issue in issues)
            {
                if (string.IsNullOrWhiteSpace(issue.TargetName))
                    continue;

                for (int i = 1; i <= shapes.Count; i++)
                {
                    var shape = shapes.Item(i);

                    if (shape.get_Name() == issue.TargetName)
                    {
                        try
                        {
                            sel.Add(shape);
                        }
                        catch { }
                        break;
                    }
                }
            }

            // Apply color ONCE
            try
            {
                sel.VisProperties.SetRealColor(255, 0, 0, 1);
            }
            catch { }

            return new McpResult
            {
                Success = true,
                Message = $"Highlighted {issues.Count} issues."
            };
        }
    }
}
