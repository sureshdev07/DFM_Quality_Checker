using DFM.MCP.Models;

namespace DFM.MCP.Core
{
    public class PingCommandHandler : IMcpCommandHandler
    {
        public string CommandType => "PING";

        public McpResult Execute(McpCommand command)
        {
            return new McpResult
            {
                Success = true,
                Message = "MCP is alive (PING OK)"
            };
        }
    }
}
