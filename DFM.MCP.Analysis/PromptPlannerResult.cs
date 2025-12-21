using DFM.MCP.Core;
using DFM.MCP.Models;

namespace DFM.MCP.Analysis
{
    public class PromptPlannerResult
    {
        public bool Success { get; set; } = true;

        // What the app should show back to user
        public string ReplyText { get; set; }

        // If not null => UI must call MCP router with this command
        public McpCommand CommandToExecute { get; set; }
    }
}
