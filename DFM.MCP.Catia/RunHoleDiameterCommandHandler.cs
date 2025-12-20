using System.Collections.Generic;
using DFM.MCP.Core;
using DFM.MCP.Models;
using INFITF;

namespace DFM.MCP.Catia
{
    public class RunHoleDiameterCommandHandler : IMcpCommandHandler
    {
        public string CommandType => "RUN_HOLE_DIAMETER";

        public McpResult Execute(McpCommand command)
        {
            Application catia = new CatiaConnector().GetRunningCatia();

            var analyzer = new HoleDiameterAnalyzer();
            List<DfmResultItem> results = analyzer.Analyze(catia);

            return new McpResult
            {
                Success = true,
                Data = results,
                Message = $"Hole diameter check completed. Issues found: {results.Count}"
            };
        }
    }
}
