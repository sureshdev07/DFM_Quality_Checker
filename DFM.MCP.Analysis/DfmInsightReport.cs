using System.Collections.Generic;

namespace DFM.MCP.Analysis
{
    public class DfmInsightReport
    {
        public int Score { get; set; }                 // 0 - 100
        public string RiskLevel { get; set; }          // Low / Medium / High
        public List<string> Insights { get; set; }     // What is wrong (AI explanation)
        public List<string> Suggestions { get; set; }  // What to do next
        public Dictionary<string, int> RuleCounts { get; set; } // RuleName -> Count

        public DfmInsightReport()
        {
            Insights = new List<string>();
            Suggestions = new List<string>();
            RuleCounts = new Dictionary<string, int>();
        }
    }
}
