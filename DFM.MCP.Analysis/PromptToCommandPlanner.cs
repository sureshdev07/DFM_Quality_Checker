using System;
using System.Globalization;
using System.Text.RegularExpressions;
using DFM.MCP.Core;
using DFM.MCP.Models;

namespace DFM.MCP.Analysis
{
    public class PromptToCommandPlanner
    {
        // Default thresholds
        private const double DefaultMinMm = 2.5;
        private const double DefaultWarnMm = 2.0;

        public PromptPlannerResult HandleUserText(string userText, PromptSession session)
        {
            // 🔴 STEP 0: Safety first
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

            // 🔁 Global reset
            if (IsReset(userText))
            {
                session.Reset();
                return new PromptPlannerResult
                {
                    ReplyText = "Session reset. Type: Analyze the part for DFM."
                };
            }

            // ==============================
            // STEP 1: Entry → Show DFM Menu
            // ==============================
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

            // ==============================
            // STEP 2: Menu Selection
            // ==============================
            if (session.Stage == PromptStage.Menu_SelectAnalysis)
            {
                if (userText == "1")
                {
                    session.Intent = PromptIntent.WallThickness;
                    session.MinThicknessMm = DefaultMinMm;
                    session.WarningThicknessMm = DefaultWarnMm;
                    session.Stage = PromptStage.Wall_AskDefaultsConfirm;

                    return new PromptPlannerResult
                    {
                        ReplyText =
                            $"Wall Thickness Analysis selected.\n\n" +
                            $"Default values:\n" +
                            $"• Minimum thickness: {session.MinThicknessMm:0.##} mm\n" +
                            $"• Warning thickness: {session.WarningThicknessMm:0.##} mm\n\n" +
                            "Do you want to continue with these values or change them?\n" +
                            "(Reply: continue / change)"
                    };
                }

                if (userText == "2")
                {
                    session.Reset();
                    return new PromptPlannerResult
                    {
                        ReplyText = "Hole Diameter Analysis will be added next. (Not implemented yet)"
                    };
                }

                if (userText == "3")
                {
                    session.Reset();
                    return new PromptPlannerResult
                    {
                        ReplyText = "Hole L/D Ratio Analysis will be added next. (Not implemented yet)"
                    };
                }

                return new PromptPlannerResult
                {
                    ReplyText = "Invalid selection. Please type 1, 2, or 3."
                };
            }

            // ==============================
            // STEP 3: Wall Thickness Flow
            // ==============================
            if (session.Intent == PromptIntent.WallThickness)
            {
                return ContinueWallThicknessFlow(userText, session);
            }

            return new PromptPlannerResult
            {
                ReplyText = "I didn't understand. Type: Analyze the part for DFM."
            };
        }

        // =========================================================
        // WALL THICKNESS CONVERSATION
        // =========================================================
        private PromptPlannerResult ContinueWallThicknessFlow(string userText, PromptSession session)
        {
            switch (session.Stage)
            {
                case PromptStage.Wall_AskDefaultsConfirm:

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

                    return new PromptPlannerResult
                    {
                        ReplyText = "Please reply with: continue OR change"
                    };

                case PromptStage.Wall_AskMinThickness:

                    if (!TryExtractNumberMm(userText, out var minMm))
                    {
                        return new PromptPlannerResult
                        {
                            ReplyText = "Invalid number. Enter minimum thickness in mm (example: 2.5)"
                        };
                    }

                    session.MinThicknessMm = minMm;
                    session.Stage = PromptStage.Wall_AskWarningThickness;

                    return new PromptPlannerResult
                    {
                        ReplyText =
                            $"Minimum thickness set to {minMm:0.##} mm.\n" +
                            "Now enter warning thickness in mm (example: 3)"
                    };

                case PromptStage.Wall_AskWarningThickness:

                    if (!TryExtractNumberMm(userText, out var warnMm))
                    {
                        return new PromptPlannerResult
                        {
                            ReplyText = "Invalid number. Enter warning thickness in mm (example: 3)"
                        };
                    }

                    if (warnMm < session.MinThicknessMm)
                    {
                        return new PromptPlannerResult
                        {
                            ReplyText =
                                $"Warning thickness ({warnMm:0.##} mm) cannot be less than minimum ({session.MinThicknessMm:0.##} mm).\n" +
                                "Please enter again."
                        };
                    }

                    session.WarningThicknessMm = warnMm;
                    session.Stage = PromptStage.Wall_ReadyToExecute;

                    return new PromptPlannerResult
                    {
                        ReplyText =
                            $"Confirmed values:\n" +
                            $"• Minimum thickness: {session.MinThicknessMm:0.##} mm\n" +
                            $"• Warning thickness: {session.WarningThicknessMm:0.##} mm\n\n" +
                            "Shall I proceed with the analysis? (yes / start / goahead)"
                    };

                case PromptStage.Wall_ReadyToExecute:

                    if (IsYes(userText))
                    {
                        return BuildExecuteWallCommand(session);
                    }

                    return new PromptPlannerResult
                    {
                        ReplyText = "Please reply: yes / start / goahead"
                    };

                default:
                    session.Reset();
                    return new PromptPlannerResult
                    {
                        ReplyText = "Session lost. Type: Analyze the part for DFM."
                    };
            }
        }

        // =========================================================
        // MCP COMMAND CREATION
        // =========================================================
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
                        MinThicknessMm = session.MinThicknessMm ?? DefaultMinMm,
                        WarningThicknessMm = session.WarningThicknessMm ?? DefaultWarnMm
                    }
                }
            };
        }

        // =========================================================
        // HELPERS
        // =========================================================
        private bool TryExtractNumberMm(string text, out double value)
        {
            value = 0;
            var match = Regex.Match(text, @"(\d+([.,]\d+)?)");
            if (!match.Success) return false;

            var raw = match.Groups[1].Value.Replace(',', '.');
            return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                   && value > 0 && value < 1000;
        }

        private bool IsReset(string t)
        {
            t = t.ToLowerInvariant();
            return t == "reset" || t == "clear" || t.Contains("start over");
        }

        private bool IsContinue(string t)
        {
            t = t.ToLowerInvariant();
            return t == "continue" || t == "ok" || t == "okay" || t.Contains("default");
        }

        private bool IsChange(string t)
        {
            t = t.ToLowerInvariant();
            return t == "change"
                || t == "edit"
                || t.Contains("change")
                || t.Contains("modify");
        }

        private bool IsYes(string t)
        {
            t = t.ToLowerInvariant();
            return t == "yes"
                || t == "start"
                || t == "goahead"
                || t == "go ahead"
                || t == "run";
        }


        private bool IsGeneralAnalysisRequest(string text)
        {
            text = text.ToLowerInvariant();
            return text.Contains("analyze")
                || text.Contains("analysis")
                || text.Contains("dfm")
                || text.Contains("check part");
        }
    }

    // Payload passed to MCP
    public class WallThicknessPromptOptions
    {
        public double MinThicknessMm { get; set; }
        public double WarningThicknessMm { get; set; }
    }
}
