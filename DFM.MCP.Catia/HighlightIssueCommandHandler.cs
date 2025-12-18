using System;
using DFM.MCP.Core;
using DFM.MCP.Models;
using INFITF;
using MECMOD;
using PARTITF;

namespace DFM.MCP.Catia
{
    public class HighlightIssueCommandHandler : IMcpCommandHandler
    {
        public string CommandType => "HIGHLIGHT_ISSUE";

        public McpResult Execute(McpCommand command)
        {
            var issue = command?.Payload as DfmResultItem;
            if (issue == null || string.IsNullOrWhiteSpace(issue.CatiaObjectId))
            {
                return new McpResult { Success = false, Message = "Invalid issue payload." };
            }

            Application catia = new CatiaConnector().GetRunningCatia();
            if (catia == null)
                return new McpResult { Success = false, Message = "CATIA not running." };

            var partDoc = catia.ActiveDocument as PartDocument;
            if (partDoc?.Part == null)
                return new McpResult { Success = false, Message = "No active CATPart." };

            Part part = partDoc.Part;

            // Phase-1 assumption: issues come from PartBody.Shapes (Pad/Pocket etc.)
            Bodies bodies = part.Bodies;
            if (bodies == null || bodies.Count < 1)
                return new McpResult { Success = false, Message = "No bodies found." };

            Body mainBody = bodies.Item(1);
            Shapes shapes = mainBody.Shapes;

            // Find shape by name
            Shape matched = null;
            for (int i = 1; i <= shapes.Count; i++)
            {
                var s = shapes.Item(i);
                string shapeName = s.get_Name();
                if (string.Equals(shapeName, issue.CatiaObjectId, StringComparison.OrdinalIgnoreCase))
                {
                    matched = s;
                    break;
                }
            }

            if (matched == null)
            {
                return new McpResult
                {
                    Success = false,
                    Message = $"Feature not found in PartBody.Shapes: '{issue.CatiaObjectId}'."
                };
            }

            // Highlight via Selection
            Selection sel = partDoc.Selection;
            sel.Clear();

            AnyObject anyObj = matched as AnyObject;
            if (anyObj == null)
            {
                return new McpResult
                {
                    Success = false,
                    Message = $"Matched feature is not selectable as AnyObject: '{matched.get_Name()}'."
                };
            }

            try
            {
                sel.Add(anyObj);
                sel.VisProperties.SetRealColor(255, 0, 0, 1); // red
            }
            catch (Exception ex)
            {
                return new McpResult
                {
                    Success = false,
                    Message = $"Failed to highlight issue: {ex.Message}"
                };
            }

            return new McpResult { Success = true, Message = "Issue highlighted." };
        }
    }
}
