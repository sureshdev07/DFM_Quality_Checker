using INFITF;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DFM.MCP.Models
{
    public class DfmResultItem
    {
        public string RuleName { get; set; }
        public string Severity { get; set; }
        public string Message { get; set; }

        // 🔑 Phase-2 core
        public string TargetType { get; set; }   // Pad / Pocket / Face
        public string TargetName { get; set; }   // "Pad.8"
    }
}
