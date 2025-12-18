using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DFM.MCP.Models
{
    public class McpCommand
    {
        public string CommandType { get; set; }
        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();

        // 🔑 This is what we pass between UI ↔ CATIA
        public object Payload { get; set; }
    }
}
