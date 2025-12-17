using DFM.MCP.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DFM.MCP.Core
{
    public interface IMcpCommandHandler
    {
        string CommandType { get; }
        McpResult Execute(McpCommand command);
    }
}
