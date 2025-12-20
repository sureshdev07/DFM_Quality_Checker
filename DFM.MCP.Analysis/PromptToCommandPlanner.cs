using System;
using System.Collections.Generic;

namespace DFM.MCP.Analysis
{
    public class PromptToCommandPlanner
    {
        public List<string> BuildPlan(string prompt)
        {
            var commands = new List<string>();

            if (string.IsNullOrWhiteSpace(prompt))
                return commands;

            string p = prompt.ToLowerInvariant();

            // Drill / hole related
            if (p.Contains("hole") || p.Contains("drill") || p.Contains("drilling"))
            {
                commands.Add("RUN_HOLE_DIAMETER");
                commands.Add("RUN_HOLE_LD_RATIO");
            }

            // Wall thickness
            if (p.Contains("wall") || p.Contains("thickness") || p.Contains("thin"))
            {
                commands.Add("RUN_WALL_THICKNESS");
            }

            // If prompt is generic: run all
            if (commands.Count == 0 && (p.Contains("dfm") || p.Contains("check") || p.Contains("analyze")))
            {
                commands.Add("RUN_WALL_THICKNESS");
                commands.Add("RUN_HOLE_DIAMETER");
                commands.Add("RUN_HOLE_LD_RATIO");
            }

            return commands;
        }
    }
}
