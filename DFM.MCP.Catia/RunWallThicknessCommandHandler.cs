using DFM.MCP.Core;
using DFM.MCP.Models;
using INFITF;
using System.Collections.Generic;

namespace DFM.MCP.Catia
{
    public class RunWallThicknessCommandHandler : IMcpCommandHandler
    {
        public string CommandType => "RUN_WALL_THICKNESS";

        public McpResult Execute(McpCommand command)
        {
            var catia = new CatiaConnector().GetRunningCatia();
            var analyzer = new WallThicknessAnalyzer();

            var results = analyzer.Analyze(catia);

            return new McpResult
            {
                Success = true,
                Data = results,
                Message = $"Wall thickness check completed. Issues found: {results.Count}"
            };
        }

    }
}