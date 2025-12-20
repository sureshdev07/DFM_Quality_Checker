using System.Collections.Generic;
using DFM.MCP.Core;
using DFM.MCP.Models;
using INFITF;

namespace DFM.MCP.Catia
{
    public class RunHoleLdRatioCommandHandler : IMcpCommandHandler
    {
        public string CommandType => "RUN_HOLE_LD_RATIO";

        public McpResult Execute(McpCommand command)
        {
            var catia = new CatiaConnector().GetRunningCatia();

            var analyzer = new HoleLdRatioAnalyzer();
            List<DfmResultItem> results = analyzer.Analyze(catia);

            return new McpResult
            {
                Success = true,
                Data = results,
                Message = $"Hole L/D ratio check completed. Issues found: {results.Count}"
            };
        }
    }
}
