using System;
using System.Globalization;
using System.Text.RegularExpressions;
using DFM.MCP.Core;
using DFM.MCP.Models;

namespace DFM.MCP.Analysis
{
    public class PromptToCommandPlanner
    {
        // ===============================
        // DEFAULT VALUES (WALL)
        // ===============================
        private const double DefaultWallMinMm = 2.5;
        private const double DefaultWallWarnMm = 2.0;

        public PromptPlannerResult HandleUserText(string userText, PromptSession session)
        {
            if (session == null)
                throw new ArgumentNullException(nameof(session));

            userText = (userText ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(userText))
            {
                return new PromptPlannerResult
                {
                    ReplyText = "Please type a prompt."
                };
            }

            // ===============================
            // RESET
            // ===============================
            if (IsReset(userText))
            {
                session.Reset();
                return new PromptPlannerResult
                {
                    ReplyText = "Session reset. Type: Analyze the part for DFM."
                };
            }

            // ===============================
            // WELCOME → WAIT FOR YES
            // ===============================
            if (session.Stage == PromptStage.Welcome_WaitForConfirmation)
            {
                if (IsYes(userText))
                {
                    session.Stage = PromptStage.Menu_SelectAnalysis;

                    return new PromptPlannerResult
                    {
                        ReplyText =
                            "Great! Let’s get started.\n\n" +
                            "DFM Analysis List:\n\n" +
                            "1️ :  Wall Thickness Analysis\n" +
                            "2️ :  Hole Diameter Analysis\n" +
                            "3️ :  Hole L/D Ratio Analysis\n\n" +
                            "Please type the number (1 / 2 / 3)."
                    };
                }

                return new PromptPlannerResult
                {
                    ReplyText = "Please reply with: Yes"
                };
            }

            // ===============================
            // ENTRY → SHOW WELCOME
            // ===============================
            if (session.Stage == PromptStage.None && IsGeneralAnalysisRequest(userText))
            {
                session.Stage = PromptStage.Welcome_WaitForConfirmation;

                return new PromptPlannerResult
                {
                    ReplyText =
                        "Hello! 👋\n" +
                        "I’m Metric Master — your Design for Manufacturing (DFM) assistant.\n\n" +
                        "How can I help you today?\n" +
                        "• Analyze the part for DFM\n\n" +
                        "Type: Yes"
                };
            }

            // ===============================
            // MENU SELECTION
            // ===============================
            if (session.Stage == PromptStage.Menu_SelectAnalysis)
            {
                // ---------- WALL ----------
                if (userText == "1")
                {
                    session.Intent = PromptIntent.WallThickness;
                    session.MinThicknessMm = DefaultWallMinMm;
                    session.WarningThicknessMm = DefaultWallWarnMm;
                    session.Stage = PromptStage.Wall_AskDefaultsConfirm;

                    return new PromptPlannerResult
                    {
                        ReplyText =
                            "Wall Thickness Analysis selected.\n\n" +
                            $"• Minimum thickness: {session.MinThicknessMm:0.##} mm\n" +
                            $"• Warning thickness: {session.WarningThicknessMm:0.##} mm\n\n" +
                            "Do you want to continue or change them?\n" +
                            "(Reply: continue / change)"
                    };
                }

                // ---------- HOLE DIAMETER ----------
                if (userText == "2")
                {
                    session.Intent = PromptIntent.HoleDiameter;
                    session.Stage = PromptStage.HoleDia_SelectProcess;

                    return new PromptPlannerResult
                    {
                        ReplyText =
                            "[DFM] Hole Diameter Analysis selected.\n\n" +
                            "Select manufacturing process:\n" +
                            "1️: Conventional drilling\n" +
                            "2️: CNC production\n" +
                            "3️: Manual drilling\n" +
                            "4️: Micro drilling (special)\n\n" +
                            "Please type the number (1 / 2 / 3 / 4)."
                    };
                }

                // ---------- HOLE L/D ----------
                if (userText == "3")
                {
                    session.Reset();
                    return new PromptPlannerResult
                    {
                        ReplyText = "Hole L/D Ratio Analysis will be implemented next."
                    };
                }

                return new PromptPlannerResult
                {
                    ReplyText = "Invalid selection. Please type 1, 2, or 3."
                };
            }

            // ===============================
            // HOLE DIAMETER → SELECT PROCESS
            // ===============================
            if (session.Intent == PromptIntent.HoleDiameter &&
                session.Stage == PromptStage.HoleDia_SelectProcess)
            {
                HoleManufacturingProcess process;

                if (userText == "1") process = HoleManufacturingProcess.ConventionalDrilling;
                else if (userText == "2") process = HoleManufacturingProcess.CncProduction;
                else if (userText == "3") process = HoleManufacturingProcess.ManualDrilling;
                else if (userText == "4") process = HoleManufacturingProcess.MicroDrilling;
                else
                {
                    return new PromptPlannerResult
                    {
                        ReplyText = "Invalid selection. Please type 1, 2, 3, or 4."
                    };
                }

                session.HoleProcess = process;

                HoleDefaults d = GetHoleDefaults(process);
                session.MinHoleDiameterMm = d.Min;
                session.WarningHoleDiameterMm = d.Warn;

                session.Stage = PromptStage.HoleDia_AskDefaultsConfirm;

                return new PromptPlannerResult
                {
                    ReplyText =
                        $"[DFM] {process} selected.\n\n" +
                        $"• Minimum diameter: {d.Min:0.##} mm\n" +
                        $"• Warning diameter: {d.Warn:0.##} mm\n\n" +
                        "Do you want to continue or change them?\n" +
                        "(Reply: continue / change)"
                };
            }

            // ===============================
            // WALL FLOW
            // ===============================
            if (session.Intent == PromptIntent.WallThickness)
                return ContinueWallThicknessFlow(userText, session);

            // ===============================
            // HOLE DIAMETER FLOW
            // ===============================
            if (session.Intent == PromptIntent.HoleDiameter)
                return ContinueHoleDiameterFlow(userText, session);

            return new PromptPlannerResult
            {
                ReplyText = "I didn't understand. Type: Analyze the part for DFM."
            };
        }

        // ======================================================
        // WALL FLOW
        // ======================================================
        private PromptPlannerResult ContinueWallThicknessFlow(string userText, PromptSession session)
        {
            if (session.Stage == PromptStage.Wall_AskDefaultsConfirm)
            {
                if (IsContinue(userText))
                {
                    session.Stage = PromptStage.Wall_ReadyToExecute;
                    return BuildExecuteWallCommand(session);
                }

                if (IsChange(userText))
                {
                    session.Stage = PromptStage.Wall_AskMinThickness;
                    return new PromptPlannerResult
                    {
                        ReplyText = "Enter minimum wall thickness in mm (example: 2.5)"
                    };
                }

                return new PromptPlannerResult { ReplyText = "Reply: continue OR change" };
            }

            if (session.Stage == PromptStage.Wall_AskMinThickness)
            {
                if (!TryExtractNumberMm(userText, out double min))
                    return new PromptPlannerResult { ReplyText = "Invalid number." };

                session.MinThicknessMm = min;
                session.Stage = PromptStage.Wall_AskWarningThickness;
                return new PromptPlannerResult { ReplyText = "Enter warning thickness in mm." };
            }

            if (session.Stage == PromptStage.Wall_AskWarningThickness)
            {
                if (!TryExtractNumberMm(userText, out double warn))
                    return new PromptPlannerResult { ReplyText = "Invalid number." };

                session.WarningThicknessMm = warn;
                session.Stage = PromptStage.Wall_ReadyToExecute;
                return BuildExecuteWallCommand(session);
            }

            return new PromptPlannerResult { ReplyText = "Wall flow error." };
        }

        private PromptPlannerResult BuildExecuteWallCommand(PromptSession session)
        {
            return new PromptPlannerResult
            {
                ReplyText = "⏳ Running wall thickness analysis...",
                CommandToExecute = new McpCommand
                {
                    CommandType = "RUN_WALL_THICKNESS",
                    Payload = new WallThicknessPromptOptions
                    {
                        MinThicknessMm = session.MinThicknessMm ?? DefaultWallMinMm,
                        WarningThicknessMm = session.WarningThicknessMm ?? DefaultWallWarnMm
                    }
                }
            };
        }

        // ======================================================
        // HOLE DIAMETER FLOW
        // ======================================================
        private PromptPlannerResult ContinueHoleDiameterFlow(string userText, PromptSession session)
        {
            if (session.Stage == PromptStage.HoleDia_AskDefaultsConfirm)
            {
                if (IsContinue(userText))
                {
                    session.Stage = PromptStage.HoleDia_ReadyToExecute;
                    return BuildExecuteHoleDiameterCommand(session);
                }

                if (IsChange(userText))
                {
                    session.Stage = PromptStage.HoleDia_AskMinDiameter;
                    return new PromptPlannerResult
                    {
                        ReplyText = "Enter minimum hole diameter in mm"
                    };
                }

                return new PromptPlannerResult { ReplyText = "Reply: continue OR change" };
            }

            if (session.Stage == PromptStage.HoleDia_AskMinDiameter)
            {
                if (!TryExtractNumberMm(userText, out double min))
                    return new PromptPlannerResult { ReplyText = "Invalid number." };

                session.MinHoleDiameterMm = min;
                session.Stage = PromptStage.HoleDia_AskWarningDiameter;
                return new PromptPlannerResult { ReplyText = "Enter warning diameter in mm." };
            }

            if (session.Stage == PromptStage.HoleDia_AskWarningDiameter)
            {
                if (!TryExtractNumberMm(userText, out double warn))
                    return new PromptPlannerResult { ReplyText = "Invalid number." };

                session.WarningHoleDiameterMm = warn;
                session.Stage = PromptStage.HoleDia_ReadyToExecute;
                return BuildExecuteHoleDiameterCommand(session);
            }

            return new PromptPlannerResult { ReplyText = "Hole diameter flow error." };
        }

        private PromptPlannerResult BuildExecuteHoleDiameterCommand(PromptSession session)
        {
            return new PromptPlannerResult
            {
                ReplyText = "⏳ Running hole diameter analysis...",
                CommandToExecute = new McpCommand
                {
                    CommandType = "RUN_HOLE_DIAMETER",
                    Payload = new HoleDiameterPromptOptions
                    {
                        Process = session.HoleProcess.Value,
                        MinDiameterMm = session.MinHoleDiameterMm.Value,
                        WarningDiameterMm = session.WarningHoleDiameterMm.Value
                    }
                }
            };
        }

        // ======================================================
        // HELPERS
        // ======================================================
        private static bool TryExtractNumberMm(string text, out double value)
        {
            value = 0;
            var m = Regex.Match(text, @"(\d+([.,]\d+)?)");
            if (!m.Success) return false;
            return double.TryParse(m.Groups[1].Value.Replace(',', '.'),
                NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static bool IsReset(string t) => t.ToLowerInvariant().Contains("reset");
        private static bool IsContinue(string t) => t.ToLowerInvariant().Contains("continue");
        private static bool IsChange(string t) => t.ToLowerInvariant().Contains("change");
        private static bool IsYes(string t) => t.ToLowerInvariant() == "yes";
        private static bool IsGeneralAnalysisRequest(string t) => t.ToLowerInvariant().Contains("analyze");

        private static HoleDefaults GetHoleDefaults(HoleManufacturingProcess p)
        {
            if (p == HoleManufacturingProcess.ConventionalDrilling) return new HoleDefaults(2.5, 3.0);
            if (p == HoleManufacturingProcess.CncProduction) return new HoleDefaults(3.0, 4.0);
            if (p == HoleManufacturingProcess.ManualDrilling) return new HoleDefaults(4.0, 5.0);
            if (p == HoleManufacturingProcess.MicroDrilling) return new HoleDefaults(0.8, 1.0);
            return new HoleDefaults(3.0, 4.0);
        }
    }

    internal struct HoleDefaults
    {
        public double Min;
        public double Warn;
        public HoleDefaults(double min, double warn) { Min = min; Warn = warn; }
    }

    public class WallThicknessPromptOptions
    {
        public double MinThicknessMm { get; set; }
        public double WarningThicknessMm { get; set; }
    }

    public class HoleDiameterPromptOptions
    {
        public HoleManufacturingProcess Process { get; set; }
        public double MinDiameterMm { get; set; }
        public double WarningDiameterMm { get; set; }
    }
}
