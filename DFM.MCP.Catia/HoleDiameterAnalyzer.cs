using System;
using System.Collections.Generic;
using DFM.MCP.Models;
using INFITF;
using MECMOD;
using PARTITF;

namespace DFM.MCP.Catia
{
    public class HoleDiameterAnalyzer
    {
        private const double MinDiameter = 2.0; // mm (change later)

        public List<DfmResultItem> Analyze(Application catiaApp)
        {
            if (catiaApp == null) throw new ArgumentNullException(nameof(catiaApp));

            var results = new List<DfmResultItem>();

            var partDoc = catiaApp.ActiveDocument as PartDocument
                ?? throw new InvalidOperationException("Active document is not a CATPart.");

            Part part = partDoc.Part;

            Bodies bodies = part.Bodies;
            if (bodies == null || bodies.Count < 1)
                throw new InvalidOperationException("No bodies found.");

            Body mainBody = bodies.Item(1);
            Shapes shapes = mainBody.Shapes;

            for (int i = 1; i <= shapes.Count; i++)
            {
                Shape shape = shapes.Item(i);

                if (!(shape is Hole hole))
                    continue;

                double diameter;
                try
                {
                    diameter = hole.Diameter.Value;
                }
                catch
                {
                    continue;
                }

                if (diameter >= MinDiameter)
                    continue;

                string name = hole.get_Name(); // ✅ confirmed by you

                results.Add(new DfmResultItem
                {
                    RuleName = "HoleDiameter",
                    Severity = "Warning",
                    Message = $"Hole diameter {diameter:F2} mm is below minimum {MinDiameter:F2} mm",
                    TargetType = "Hole",
                    TargetName = name
                });
            }

            return results;
        }
    }
}
