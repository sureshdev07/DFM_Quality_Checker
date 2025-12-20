using DFM.MCP.Core;
using DFM.MCP.Models;
using INFITF;
using MECMOD;
using PARTITF;
using System;

namespace DFM.MCP.Catia
{
    public class HighlightIssueCommandHandler : IMcpCommandHandler
    {
        public string CommandType => "HIGHLIGHT_ISSUE";

        public McpResult Execute(McpCommand command)
        {
            var issue = command.Payload as DfmResultItem;
            if (issue == null)
            {
                return new McpResult { Success = false, Message = "Invalid payload." };
            }

            var catia = new CatiaConnector().GetRunningCatia();
            if (catia == null)
            {
                return new McpResult { Success = false, Message = "CATIA not running." };
            }

            var partDoc = catia.ActiveDocument as PartDocument;
            if (partDoc == null)
            {
                return new McpResult { Success = false, Message = "No active CATPart." };
            }

            var part = partDoc.Part;
            var bodies = part.Bodies;
            if (bodies == null || bodies.Count < 1)
            {
                return new McpResult { Success = false, Message = "No PartBody found." };
            }

            Body mainBody = bodies.Item(1);
            Shapes shapes = mainBody.Shapes;

            Shape matched = null;

            for (int i = 1; i <= shapes.Count; i++)
            {
                var shape = shapes.Item(i);
                string name = shape.get_Name();

                if (string.Equals(name, issue.TargetName, StringComparison.OrdinalIgnoreCase))
                {
                    matched = shape;
                    break;
                }
            }

            if (matched == null)
            {
                return new McpResult
                {
                    Success = false,
                    Message = $"Feature not found: {issue.TargetName}"
                };
            }

            var sel = partDoc.Selection;
            sel.Clear();
            sel.Add(matched);

            sel.VisProperties.SetRealColor(255, 0, 0, 1);

            return new McpResult
            {
                Success = true,
                Message = "Issue highlighted."
            };
        }
    }
}
