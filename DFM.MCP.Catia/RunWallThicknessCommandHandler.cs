using DFM.MCP.Core;
using DFM.MCP.Models;
using DFM.MCP.Analysis;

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

            // Get options from the payload if present
            var options = command.Payload as WallThicknessPromptOptions;

            // If options are null, use some default values (e.g., 2.0mm min, 2.5mm warning)
            double minThickness = options?.MinThicknessMm ?? 2.0;
            double warningThickness = options?.WarningThicknessMm ?? 2.5;

            var analyzer = new WallThicknessAnalyzer();
            var results = analyzer.Analyze(catia, minThickness, warningThickness);

            return new McpResult
            {
                Success = true,
                Data = results,
                Message = $"Wall thickness check completed. Issues found: {results.Count}"
            };
        }
    }
}
