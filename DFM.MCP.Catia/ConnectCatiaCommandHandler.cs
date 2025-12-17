using DFM.MCP.Core;
using DFM.MCP.Models;
using INFITF;

namespace DFM.MCP.Catia
{
    public class ConnectCatiaCommandHandler : IMcpCommandHandler
    {
        public string CommandType => "CONNECT_CATIA";

        public McpResult Execute(McpCommand command)
        {
            try
            {
                var connector = new CatiaConnector();
                Application catia = connector.GetRunningCatia();

                Document activeDoc = catia.ActiveDocument;


                return new McpResult
                {
                    Success = true,
                    Message = $"Connected to CATIA)"
                };
            }
            catch (System.Exception ex)
            {
                return new McpResult
                {
                    Success = false,
                    Message = ex.Message
                };
            }
        }
    }
}
