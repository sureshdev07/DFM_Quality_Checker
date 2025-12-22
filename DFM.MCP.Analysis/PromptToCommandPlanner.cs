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
                    ReplyText = "Please type a prompt. Example: Analyze the part for DFM."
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
            // STEP 1 – ENTRY → MENU
            // ===============================
            if (session.Stage == PromptStage.None && IsGeneralAnalysisRequest(userText))
            {
                session.Stage = PromptStage.Menu_SelectAnalysis;

                return new PromptPlannerResult
                {
                    ReplyText =
                        "DFM Analysis List:\n\n" +
                        "1️⃣ Wall Thickness Analysis\n" +
                        "2️⃣ Hole Diameter Analysis\n" +
                        "3️⃣ Hole L/D Ratio Analysis\n\n" +
                        "Please type the number (1 / 2 / 3)."
                };
            }

            // ===============================
            // STEP 2 – MENU SELECTION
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
                            "Default values:\n" +
                            string.Format("• Minimum thickness: {0:0.##} mm\n", session.MinThicknessMm) +
                            string.Format("• Warning thickness: {0:0.##} mm\n\n", session.WarningThicknessMm) +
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
                            "1️⃣ Conventional drilling\n" +
                            "2️⃣ CNC production\n" +
                            "3️⃣ Manual drilling\n" +
                            "4️⃣ Micro drilling (special)\n\n" +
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
            // HOLE DIAMETER: Select process
            // ===============================
            if (session.Intent == PromptIntent.HoleDiameter &&
                session.Stage == PromptStage.HoleDia_SelectProcess)
            {
                HoleManufacturingProcess process;

                if (userText == "1")
                    process = HoleManufacturingProcess.ConventionalDrilling;
                else if (userText == "2")
                    process = HoleManufacturingProcess.CncProduction;
                else if (userText == "3")
                    process = HoleManufacturingProcess.ManualDrilling;
                else if (userText == "4")
                    process = HoleManufacturingProcess.MicroDrilling;
                else
                {
                    return new PromptPlannerResult
                    {
                        ReplyText = "Invalid selection. Please type 1, 2, 3, or 4."
                    };
                }

                session.HoleProcess = process;

                HoleDefaults defaults = GetHoleDefaults(process);
                session.MinHoleDiameterMm = defaults.Min;
                session.WarningHoleDiameterMm = defaults.Warn;

                session.Stage = PromptStage.HoleDia_AskDefaultsConfirm;

                return new PromptPlannerResult
                {
                    ReplyText =
                        string.Format("[DFM] {0} selected.\n\n", process) +
                        "Default hole diameter rules:\n" +
                        string.Format("• Minimum diameter: {0:0.##} mm\n", session.MinHoleDiameterMm) +
                        string.Format("• Warning diameter: {0:0.##} mm\n\n", session.WarningHoleDiameterMm) +
                        "Do you want to continue with these values or change them?\n" +
                        "(Reply: continue / change)"
                };
            }

            // ===============================
            // WALL FLOW
            // ===============================
            if (session.Intent == PromptIntent.WallThickness)
            {
                return ContinueWallThicknessFlow(userText, session);
            }

            // ===============================
            // HOLE DIAMETER FLOW
            // ===============================
            if (session.Intent == PromptIntent.HoleDiameter)
            {
                return ContinueHoleDiameterFlow(userText, session);
            }

            return new PromptPlannerResult
            {
                ReplyText = "I didn't understand. Type: Analyze the part for DFM."
            };
        }

        // ======================================================
        // WALL FLOW (FULL)
        // ======================================================
        private PromptPlannerResult ContinueWallThicknessFlow(string userText, PromptSession session)
        {
            if (session.Stage == PromptStage.Wall_AskDefaultsConfirm)
            {
                if (IsContinue(userText))
                {
                    session.Stage = PromptStage.Wall_ReadyToExecute;
                    return new PromptPlannerResult
                    {
                        ReplyText = "Shall I proceed with wall thickness analysis? (yes / start / goahead)",
                        Success = true
                    };
                }

                if (IsChange(userText))
                {
                    session.Stage = PromptStage.Wall_AskMinThickness;
                    return new PromptPlannerResult
                    {
                        ReplyText = "Enter minimum wall thickness in mm (example: 2.5)"
                    };
                }

                return new PromptPlannerResult
                {
                    ReplyText = "Please reply with: continue OR change"
                };
            }

            if (session.Stage == PromptStage.Wall_AskMinThickness)
            {
                double minMm;
                if (!TryExtractNumberMm(userText, out minMm))
                {
                    return new PromptPlannerResult
                    {
                        ReplyText = "Invalid number. Enter minimum wall thickness in mm (example: 2.5)"
                    };
                }

                session.MinThicknessMm = minMm;
                session.Stage = PromptStage.Wall_AskWarningThickness;

                return new PromptPlannerResult
                {
                    ReplyText =
                        string.Format("Minimum thickness set to {0:0.##} mm.\n", minMm) +
                        "Now enter warning thickness in mm (example: 3)"
                };
            }

            if (session.Stage == PromptStage.Wall_AskWarningThickness)
            {
                double warnMm;
                if (!TryExtractNumberMm(userText, out warnMm))
                {
                    return new PromptPlannerResult
                    {
                        ReplyText = "Invalid number. Enter warning thickness in mm (example: 3)"
                    };
                }

                if (session.MinThicknessMm.HasValue && warnMm < session.MinThicknessMm.Value)
                {
                    return new PromptPlannerResult
                    {
                        ReplyText = "Warning thickness cannot be less than minimum. Please enter again."
                    };
                }

                session.WarningThicknessMm = warnMm;
                session.Stage = PromptStage.Wall_ReadyToExecute;

                return new PromptPlannerResult
                {
                    ReplyText =
                        "Confirmed values:\n" +
                        string.Format("• Minimum thickness: {0:0.##} mm\n", session.MinThicknessMm) +
                        string.Format("• Warning thickness: {0:0.##} mm\n\n", session.WarningThicknessMm) +
                        "Shall I proceed with the analysis? (yes / start / goahead)"
                };
            }

            if (session.Stage == PromptStage.Wall_ReadyToExecute)
            {
                if (IsYes(userText))
                {
                    return BuildExecuteWallCommand(session);
                }

                return new PromptPlannerResult
                {
                    ReplyText = "Please reply: yes / start / goahead"
                };
            }

            return new PromptPlannerResult
            {
                ReplyText = "Wall flow error. Type reset."
            };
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
        // HOLE DIAMETER FLOW (FULL)
        // ======================================================
        private PromptPlannerResult ContinueHoleDiameterFlow(string userText, PromptSession session)
        {
            if (session.Stage == PromptStage.HoleDia_AskDefaultsConfirm)
            {
                if (IsContinue(userText))
                {
                    session.Stage = PromptStage.HoleDia_ReadyToExecute;
                    return new PromptPlannerResult
                    {
                        ReplyText = "Shall I proceed with hole diameter analysis? (yes / start / goahead)"
                    };
                }

                if (IsChange(userText))
                {
                    session.Stage = PromptStage.HoleDia_AskMinDiameter;
                    return new PromptPlannerResult
                    {
                        ReplyText = "Enter minimum hole diameter in mm (example: 2.5)"
                    };
                }

                return new PromptPlannerResult
                {
                    ReplyText = "Please reply with: continue OR change"
                };
            }

            if (session.Stage == PromptStage.HoleDia_AskMinDiameter)
            {
                double minDia;
                if (!TryExtractNumberMm(userText, out minDia))
                {
                    return new PromptPlannerResult
                    {
                        ReplyText = "Invalid number. Enter minimum hole diameter in mm (example: 2.5)"
                    };
                }

                session.MinHoleDiameterMm = minDia;
                session.Stage = PromptStage.HoleDia_AskWarningDiameter;

                return new PromptPlannerResult
                {
                    ReplyText =
                        string.Format("Minimum hole diameter set to {0:0.##} mm.\n", minDia) +
                        "Now enter warning hole diameter in mm (example: 3)"
                };
            }

            if (session.Stage == PromptStage.HoleDia_AskWarningDiameter)
            {
                double warnDia;
                if (!TryExtractNumberMm(userText, out warnDia))
                {
                    return new PromptPlannerResult
                    {
                        ReplyText = "Invalid number. Enter warning hole diameter in mm (example: 3)"
                    };
                }

                if (session.MinHoleDiameterMm.HasValue && warnDia < session.MinHoleDiameterMm.Value)
                {
                    return new PromptPlannerResult
                    {
                        ReplyText = "Warning diameter cannot be less than minimum. Please enter again."
                    };
                }

                session.WarningHoleDiameterMm = warnDia;
                session.Stage = PromptStage.HoleDia_ReadyToExecute;

                return new PromptPlannerResult
                {
                    ReplyText =
                        "Confirmed values:\n" +
                        string.Format("• Minimum diameter: {0:0.##} mm\n", session.MinHoleDiameterMm) +
                        string.Format("• Warning diameter: {0:0.##} mm\n\n", session.WarningHoleDiameterMm) +
                        "Shall I proceed with the analysis? (yes / start / goahead)"
                };
            }

            if (session.Stage == PromptStage.HoleDia_ReadyToExecute)
            {
                if (IsYes(userText))
                {
                    return BuildExecuteHoleDiameterCommand(session);
                }

                return new PromptPlannerResult
                {
                    ReplyText = "Please reply: yes / start / goahead"
                };
            }

            return new PromptPlannerResult
            {
                ReplyText = "Hole diameter flow error. Type reset."
            };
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
                        Process = session.HoleProcess.Value,   // ✅ ENUM
                        MinDiameterMm = session.MinHoleDiameterMm.Value,
                        WarningDiameterMm = session.WarningHoleDiameterMm.Value
                    }
                }
            };

        }

        // ======================================================
        // HOLE DEFAULTS
        // ======================================================
        private static HoleDefaults GetHoleDefaults(HoleManufacturingProcess process)
        {
            if (process == HoleManufacturingProcess.ConventionalDrilling)
                return new HoleDefaults(2.5, 3.0);

            if (process == HoleManufacturingProcess.CncProduction)
                return new HoleDefaults(3.0, 4.0);

            if (process == HoleManufacturingProcess.ManualDrilling)
                return new HoleDefaults(4.0, 5.0);

            if (process == HoleManufacturingProcess.MicroDrilling)
                return new HoleDefaults(0.8, 1.0);

            return new HoleDefaults(3.0, 4.0);
        }

        // ======================================================
        // HELPERS
        // ======================================================
        private static bool TryExtractNumberMm(string text, out double value)
        {
            value = 0;

            Match match = Regex.Match(text ?? "", @"(\d+([.,]\d+)?)");
            if (!match.Success) return false;

            string raw = match.Groups[1].Value.Replace(',', '.');

            if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return false;

            return value > 0 && value < 1000;
        }

        private static bool IsReset(string t)
        {
            t = (t ?? "").ToLowerInvariant();
            return t == "reset" || t == "clear" || t.Contains("start over");
        }

        private static bool IsContinue(string t)
        {
            t = (t ?? "").ToLowerInvariant();
            return t == "continue" || t == "ok" || t == "okay";
        }

        private static bool IsChange(string t)
        {
            t = (t ?? "").ToLowerInvariant();
            return t.Contains("change") || t.Contains("edit") || t.Contains("modify");
        }

        private static bool IsYes(string t)
        {
            t = (t ?? "").ToLowerInvariant();
            return t == "yes" || t == "start" || t == "goahead" || t == "go ahead" || t == "run";
        }

        private static bool IsGeneralAnalysisRequest(string text)
        {
            text = (text ?? "").ToLowerInvariant();
            return text.Contains("analyze")
                || text.Contains("analysis")
                || text.Contains("dfm")
                || text.Contains("check part");
        }
    }

    // ======================================================
    // SUPPORT TYPES
    // ======================================================
    internal struct HoleDefaults
    {
        public double Min;
        public double Warn;

        public HoleDefaults(double min, double warn)
        {
            Min = min;
            Warn = warn;
        }
    }

    public class WallThicknessPromptOptions
    {
        public double MinThicknessMm { get; set; }
        public double WarningThicknessMm { get; set; }
    }

    public class HoleDiameterPromptOptions
    {
        // Manufacturing process selected by user
        public HoleManufacturingProcess Process { get; set; }

        // Rule thresholds
        public double MinDiameterMm { get; set; }
        public double WarningDiameterMm { get; set; }
    }
}
