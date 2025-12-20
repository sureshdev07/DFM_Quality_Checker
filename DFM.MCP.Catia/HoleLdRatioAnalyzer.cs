using System;
using System.Collections.Generic;
using DFM.MCP.Models;
using INFITF;
using MECMOD;
using PARTITF;

namespace DFM.MCP.Catia
{
    public class HoleLdRatioAnalyzer
    {
        private const double MaxRatio = 5.0; // L/D (depth / diameter)

        public List<DfmResultItem> Analyze(Application catiaApp)
        {
            if (catiaApp == null) throw new ArgumentNullException(nameof(catiaApp));

            var results = new List<DfmResultItem>();

            var partDoc = catiaApp.ActiveDocument as PartDocument
                ?? throw new InvalidOperationException("Active document is not a CATPart.");

            Part part = partDoc.Part;

            Body mainBody = part.Bodies.Item(1);
            Shapes shapes = mainBody.Shapes;

            for (int i = 1; i <= shapes.Count; i++)
            {
                Shape shape = shapes.Item(i);

                if (!(shape is Hole hole))
                    continue;

                double diameter;
                double depth;

                try
                {
                    diameter = hole.Diameter.Value;
                }
                catch
                {
                    continue;
                }

                // Diameter must be > 0 to avoid divide-by-zero
                if (diameter <= 0.0)
                    continue;

                // ✅ Depth extraction (Phase-2 deterministic)
                // Through holes can be tricky; we handle simple cases first
                if (!TryGetHoleDepth(hole, out depth))
                    continue;

                if (depth <= 0.0)
                    continue;

                double ratio = depth / diameter;

                if (ratio <= MaxRatio)
                    continue;

                string name = hole.get_Name();

                results.Add(new DfmResultItem
                {
                    RuleName = "HoleLdRatio",
                    Severity = "Warning",
                    Message = $"Hole L/D ratio is {ratio:F2} (Depth {depth:F2} / Dia {diameter:F2}). Max allowed is {MaxRatio:F2}.",
                    TargetType = "Hole",
                    TargetName = name
                });
            }

            return results;
        }

        /// <summary>
        /// Safely extract hole depth for deterministic testing.
        /// We support simple holes where depth is defined as a numeric value.
        /// </summary>
        private bool TryGetHoleDepth(Hole hole, out double depth)
        {
            depth = 0.0;

            try
            {
                // Many CATIA holes expose depth through BottomLimit / Limit or ThreadDepth etc.
                // For simple drilled holes (not up-to-surface), this commonly works:
                depth = hole.BottomLimit.Dimension.Value;
                depth = Math.Abs(depth);
                return depth > 0.0;
            }
            catch
            {
                // If your CATIA hole type doesn't support BottomLimit, we skip for now (Phase-2 Step-A).
                return false;
            }
        }
    }
}
