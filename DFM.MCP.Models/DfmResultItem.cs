using System;

namespace DFM.MCP.Models
{
    public class DfmResultItem
    {
        // ✅ Existing fields (KEEP - do not change)
        public string RuleName { get; set; }
        public string Severity { get; set; }
        public string Message { get; set; }

        // 🔑 Phase-2 core (KEEP)
        public string TargetType { get; set; }   // Pad / Pocket / Face / Hole
        public string TargetName { get; set; }   // "Pad.8" / "Hole.3"

        // ✅ NEW (ADD) - for highlighting by COM object (optional)
        public object CatiaReference { get; set; }

        // ✅ NEW (ADD) - optional convenience alias (so future code can use Rule)
        public string Rule
        {
            get => RuleName;
            set => RuleName = value;
        }
    }
}
