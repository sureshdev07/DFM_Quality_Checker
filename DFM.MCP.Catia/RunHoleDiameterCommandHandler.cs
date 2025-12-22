using System;
using System.Collections.Generic;
using DFM.MCP.Analysis;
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
            if (!(command.Payload is HoleDiameterPromptOptions options))
            {
                return new McpResult
                {
                    Success = false,
                    Message = "Invalid hole diameter options."
                };
            }

            Application catia = new CatiaConnector().GetRunningCatia();
            if (catia == null)
            {
                return new McpResult
                {
                    Success = false,
                    Message = "CATIA is not running."
                };
            }

            var analyzer = new HoleDiameterAnalyzer(
                options.MinDiameterMm,
                options.WarningDiameterMm
            );

            List<DfmResultItem> results;

            try
            {
                results = analyzer.Analyze(catia);
            }
            catch (Exception ex)
            {
                return new McpResult
                {
                    Success = false,
                    Message = "Hole diameter analysis failed: " + ex.Message
                };
            }

            return new McpResult
            {
                Success = true,
                Data = results,
                Message = $"Hole diameter analysis completed. Issues found: {results.Count}"
            };
        }
    }
}
