using System;
using System.Collections.Generic;
using DFM.MCP.Models;
using INFITF;
using MECMOD;
using PARTITF;

namespace DFM.MCP.Catia
{
    public class WallThicknessAnalyzer
    {
        public List<DfmResultItem> Analyze(Application catiaApp, double minThickness, double warningThickness)
        {
            if (catiaApp == null) throw new ArgumentNullException(nameof(catiaApp));

            var results = new List<DfmResultItem>();

            var partDoc = catiaApp.ActiveDocument as PartDocument
                ?? throw new InvalidOperationException("Active document is not a CATPart.");

            Part part = partDoc.Part;
            Bodies bodies = part.Bodies;
            if (bodies == null || bodies.Count < 1)
                throw new InvalidOperationException("No bodies found in active CATPart.");

            Body mainBody = bodies.Item(1);
            Shapes shapes = mainBody.Shapes;

            for (int i = 1; i <= shapes.Count; i++)
            {
                Shape shape = shapes.Item(i);

                if (shape is Pad pad)
                {
                    CheckPadThickness(part, pad, results, minThickness, warningThickness);
                    continue;
                }

                // You can handle other shapes like Pocket here if needed
            }

            return results;
        }

        private static void CheckPadThickness(Part part, Pad pad, List<DfmResultItem> results, double minThickness, double warningThickness)
        {
            if (pad == null) return;

            double length = 0.0;
            try
            {
                double firstlength = pad.FirstLimit.Dimension.Value;
                double secondlength = pad.SecondLimit.Dimension.Value;
                length = Math.Abs(firstlength + secondlength);
            }
            catch
            {
                // Skip pads we can't measure easily in this phase
                return;
            }

            if (length >= minThickness)
                return;

            string severity = length < warningThickness ? "Error" : "Warning";

            results.Add(new DfmResultItem
            {
                RuleName = "WallThickness",
                Severity = severity,
                Message = $"Pad thickness {length:F2} mm is below minimum {minThickness:F2} mm",
                TargetType = "Pad",
                TargetName = pad.get_Name()
            });
        }
    }
}
