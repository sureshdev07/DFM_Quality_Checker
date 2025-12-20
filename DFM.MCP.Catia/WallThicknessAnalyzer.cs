using System;
using System.Collections.Generic;
using DFM.MCP.Models;
using INFITF;
using MECMOD;
using PARTITF;

namespace DFM.MCP.Catia
{
    /// <summary>
    /// Phase 2 – Step 1 (Deterministic):
    /// Simple wall thickness rule based on feature thickness.
    ///
    /// For validation we detect "thin" pads (and optionally pockets) by reading their limit length.
    /// This is a clean and reliable first rule before doing face-to-face (advanced) analysis.
    /// </summary>
    public class WallThicknessAnalyzer
    {
        // ✅ Change these later from UI/config
        private const double MinThickness = 2.5;      // below this => issue
        private const double WarningThickness = 2.0;  // below this => Error, else Warning

        public List<DfmResultItem> Analyze(Application catiaApp)
        {
            if (catiaApp == null) throw new ArgumentNullException(nameof(catiaApp));

            var results = new List<DfmResultItem>();

            // ActiveDocument must be a CATPart
            var partDoc = catiaApp.ActiveDocument as PartDocument
                ?? throw new InvalidOperationException("Active document is not a CATPart.");

            Part part = partDoc.Part;

            // We will check features in the first body (PartBody)
            Bodies bodies = part.Bodies;
            if (bodies == null || bodies.Count < 1)
                throw new InvalidOperationException("No bodies found in active CATPart.");

            Body mainBody = bodies.Item(1);
            Shapes shapes = mainBody.Shapes;

            // Loop through all shapes and check only what we support for Phase 2.1
            for (int i = 1; i <= shapes.Count; i++)
            {
                Shape shape = shapes.Item(i);

                // ✅ Rule 1: Check Pad thickness (Pad first limit length)
                if (shape is Pad pad)
                {
                    CheckPadThickness(part, pad, results);
                    continue;
                }

                // Optional: later you can add Pocket check too (commented to keep Phase 2.1 clean)
                // if (shape is Pocket pocket)
                // {
                //     CheckPocketThickness(part, pocket, results);
                //     continue;
                // }
            }

            return results;
        }

        private static void CheckPadThickness(Part part, Pad pad, List<DfmResultItem> results)
        {
            if (pad == null) return;

            // Pad.FirstLimit.Dimension.Value gives the pad length
            // This is a deterministic thickness proxy for our first rule validation.
            double firstlength = 0.0;
            double secondlength = 0.0;
            double length = 0.0;

            try
            {
                // FirstLimit exists for standard pads
                firstlength = pad.FirstLimit.Dimension.Value;
                secondlength = pad.SecondLimit.Dimension.Value;
                length = firstlength + secondlength;
            }
            catch
            {
                // Some pads might be defined differently (up-to-surface etc.)
                // For Phase 2.1 we skip those safely.
                return;
            }

            // If the pad is reversed or mirrored, length still returns positive.
            // We consider the absolute value for safety.
            length = Math.Abs(length);

            if (length >= MinThickness)
                return;

            string severity = length < WarningThickness ? "Error" : "Warning";

            results.Add(new DfmResultItem
            {
                RuleName = "WallThickness",
                Severity = severity,
                Message = $"Pad thickness {length:F2} mm is below minimum {MinThickness:F2} mm",
                TargetType = "Pad",
                TargetName = pad.get_Name()

            });
        }

        // Optional (for later):
        // Pocket depth check can be used as a crude "thin remaining material" proxy only in simple parts.
        // This becomes tricky quickly, so keep it OFF until Phase 2.2/2.3.
        /*
        private static void CheckPocketThickness(Part part, Pocket pocket, List<DfmResultItem> results)
        {
            if (pocket == null) return;

            double depth = 0.0;

            try
            {
                depth = pocket.FirstLimit.Dimension.Value;
            }
            catch
            {
                return;
            }

            depth = Math.Abs(depth);

            if (depth >= MinThickness)
                return;

            string severity = depth < WarningThickness ? "Error" : "Warning";

            results.Add(new DfmResultItem
            {
                RuleName = "WallThickness",
                Severity = severity,
                Message = $"Pocket depth {depth:F2} mm is below minimum {MinThickness:F2} mm",
                CatiaReference = part.CreateReferenceFromObject(pocket)
            });
        }
        */
    }
}
