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
        private readonly double _minDiameterMm;
        private readonly double _warningDiameterMm;

        // ✅ Constructor receives rules (from Prompt → MCP)
        public HoleDiameterAnalyzer(double minDiameterMm, double warningDiameterMm)
        {
            _minDiameterMm = minDiameterMm;
            _warningDiameterMm = warningDiameterMm;
        }

        public List<DfmResultItem> Analyze(Application catiaApp)
        {
            if (catiaApp == null)
                throw new ArgumentNullException(nameof(catiaApp));

            var results = new List<DfmResultItem>();

            var partDoc = catiaApp.ActiveDocument as PartDocument
                ?? throw new InvalidOperationException("Active document is not a CATPart.");

            Part part = partDoc.Part;
            Bodies bodies = part.Bodies;

            if (bodies == null || bodies.Count < 1)
                return results;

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

                string holeName = hole.get_Name();

                // 🔴 ERROR – below minimum
                if (diameter < _minDiameterMm)
                {
                    results.Add(new DfmResultItem
                    {
                        RuleName = "HoleDiameter",
                        Severity = "Error",
                        Message =
                            $"Hole diameter {diameter:0.##} mm is below minimum {_minDiameterMm:0.##} mm",
                        TargetType = "Hole",
                        TargetName = holeName
                    });

                    continue;
                }

                // ⚠️ WARNING – between min and warning
                if (diameter < _warningDiameterMm)
                {
                    results.Add(new DfmResultItem
                    {
                        RuleName = "HoleDiameter",
                        Severity = "Warning",
                        Message =
                            $"Hole diameter {diameter:0.##} mm is below warning {_warningDiameterMm:0.##} mm",
                        TargetType = "Hole",
                        TargetName = holeName
                    });
                }
            }

            return results;
        }
    }
}
