using System;
using System.Globalization;
using System.Text.RegularExpressions;
using DFM.MCP.Core;
using DFM.MCP.Models;

namespace DFM.MCP.Analysis
{
    public class PromptToCommandPlanner
    {
        // Defaults (your tool can display these)
        private const double DefaultMinMm = 2.5;
        private const double DefaultWarnMm = 2.0;

        public PromptPlannerResult HandleUserText(string userText, PromptSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            userText = (userText ?? "").Trim();

            if (string.IsNullOrWhiteSpace(userText))
            {
                return new PromptPlannerResult
                {
                    Success = false,
                    ReplyText = "Please type a prompt. Example: Check wall thickness issues in this part."
                };
            }

            // Global reset words (optional but useful)
            if (IsReset(userText))
            {
                session.Reset();
                return new PromptPlannerResult
                {
                    ReplyText = "Okay. Session reset. Tell me what you want to check (wall thickness / holes)."
                };
            }

            // If no intent yet -> detect intent from userText
            if (session.Intent == PromptIntent.None)
            {
                var intent = DetectIntent(userText);
                if (intent == PromptIntent.None)
                {
                    return new PromptPlannerResult
                    {
                        ReplyText =
                            "I didn't understand. Try:\n" +
                            "• Check wall thickness issues\n" +
                            "• Check hole diameter issues\n" +
                            "• Check hole L/D issues"
                    };
                }

                // Start WALL flow
                if (intent == PromptIntent.WallThickness)
                {
                    session.Intent = PromptIntent.WallThickness;

                    // Pre-fill defaults (but allow user to change)
                    session.MinThicknessMm = DefaultMinMm;
                    session.WarningThicknessMm = DefaultWarnMm;

                    session.Stage = PromptStage.Wall_AskDefaultsConfirm;

                    return new PromptPlannerResult
                    {
                        ReplyText =
                            $"Wall thickness check defaults:\n" +
                            $"• Minimum thickness: {session.MinThicknessMm:0.##} mm\n" +
                            $"• Warning thickness: {session.WarningThicknessMm:0.##} mm\n\n" +
                            "Do you want to continue with these values, or change them? (reply: continue / change)"
                    };
                }
            }

            // Intent already selected -> continue conversation
            if (session.Intent == PromptIntent.WallThickness)
            {
                return ContinueWallThicknessFlow(userText, session);
            }

            // fallback
            return new PromptPlannerResult
            {
                ReplyText = "Not supported yet."
            };
        }

        private PromptPlannerResult ContinueWallThicknessFlow(string userText, PromptSession session)
        {
            switch (session.Stage)
            {
                case PromptStage.Wall_AskDefaultsConfirm:
                    if (IsContinue(userText))
                    {
                        session.Stage = PromptStage.Wall_ReadyToExecute;
                        return ConfirmAndExecuteWall(session);
                    }

                    if (IsChange(userText))
                    {
                        session.Stage = PromptStage.Wall_AskMinThickness;
                        return new PromptPlannerResult
                        {
                            ReplyText = "Okay. What is the minimum wall thickness (mm)? Example: 2.5"
                        };
                    }

                    return new PromptPlannerResult
                    {
                        ReplyText = "Please reply with: continue OR change"
                    };

                case PromptStage.Wall_AskMinThickness:
                    {
                        if (!TryExtractNumberMm(userText, out var minMm))
                        {
                            return new PromptPlannerResult
                            {
                                ReplyText = "I couldn't read the number. Please type only the minimum thickness in mm (example: 2.5)."
                            };
                        }

                        session.MinThicknessMm = minMm;
                        session.Stage = PromptStage.Wall_AskWarningThickness;

                        return new PromptPlannerResult
                        {
                            ReplyText =
                                $"Confirmed minimum thickness: {session.MinThicknessMm:0.##} mm.\n" +
                                "Now provide the warning thickness (mm). Example: 3"
                        };
                    }

                case PromptStage.Wall_AskWarningThickness:
                    {
                        if (!TryExtractNumberMm(userText, out var warnMm))
                        {
                            return new PromptPlannerResult
                            {
                                ReplyText = "I couldn't read the number. Please type only the warning thickness in mm (example: 3)."
                            };
                        }

                        session.WarningThicknessMm = warnMm;

                        // Validation rule: warning should be >= min (your choice)
                        if (session.WarningThicknessMm < session.MinThicknessMm)
                        {
                            return new PromptPlannerResult
                            {
                                ReplyText =
                                    $"Warning thickness ({session.WarningThicknessMm:0.##} mm) cannot be smaller than minimum ({session.MinThicknessMm:0.##} mm).\n" +
                                    "Please enter warning thickness again."
                            };
                        }

                        session.Stage = PromptStage.Wall_ReadyToExecute;

                        return new PromptPlannerResult
                        {
                            ReplyText =
                                $"Confirmed:\n" +
                                $"• Minimum thickness: {session.MinThicknessMm:0.##} mm\n" +
                                $"• Warning thickness: {session.WarningThicknessMm:0.##} mm\n\n" +
                                "Shall I proceed with the analysis? (reply: yes / start / goahead)"
                        };
                    }

                case PromptStage.Wall_ReadyToExecute:
                    if (IsYes(userText))
                    {
                        return ConfirmAndExecuteWall(session);
                    }

                    return new PromptPlannerResult
                    {
                        ReplyText = "Please reply: yes / start / goahead"
                    };

                default:
                    session.Reset();
                    return new PromptPlannerResult
                    {
                        ReplyText = "Session lost state. Resetting. Please type: Check wall thickness issues."
                    };
            }
        }

        private PromptPlannerResult ConfirmAndExecuteWall(PromptSession session)
        {
            // IMPORTANT:
            // We will execute MCP command RUN_WALL_THICKNESS.
            // Payload will carry thresholds (even if handler currently ignores it).
            var payload = new WallThicknessPromptOptions
            {
                MinThicknessMm = session.MinThicknessMm ?? DefaultMinMm,
                WarningThicknessMm = session.WarningThicknessMm ?? DefaultWarnMm
            };

            return new PromptPlannerResult
            {
                ReplyText = "⏳ Running wall thickness analysis..."
,
                CommandToExecute = new McpCommand
                {
                    CommandType = "RUN_WALL_THICKNESS",
                    Payload = payload
                }
            };
        }

        private PromptIntent DetectIntent(string text)
        {
            var t = text.ToLowerInvariant();

            // WALL THICKNESS intent
            if (t.Contains("wall") && t.Contains("thick"))
                return PromptIntent.WallThickness;

            // Later:
            // if (t.Contains("hole") && t.Contains("diameter")) return PromptIntent.HoleDiameter;
            // if (t.Contains("hole") && (t.Contains("l/d") || t.Contains("ld") || t.Contains("ratio"))) return PromptIntent.HoleLdRatio;

            return PromptIntent.None;
        }

        private bool TryExtractNumberMm(string text, out double value)
        {
            value = 0;

            // Accept formats:
            // "2.5", "2.5 mm", "2,5", "2,5mm"
            var match = Regex.Match(text, @"(\d+([.,]\d+)?)");
            if (!match.Success) return false;

            var raw = match.Groups[1].Value.Replace(',', '.');

            if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return false;

            // Basic sanity check
            if (value <= 0 || value > 1000) return false;

            return true;
        }

        private bool IsReset(string t)
        {
            t = t.ToLowerInvariant();
            return t == "reset" || t == "clear" || t.Contains("start over");
        }

        private bool IsContinue(string t)
        {
            t = t.ToLowerInvariant();
            return t == "continue" || t == "ok" || t == "okay" || t == "use default" || t == "defaults";
        }

        private bool IsChange(string t)
        {
            t = t.ToLowerInvariant();
            return t == "change" || t == "edit" || t.Contains("i want to change");
        }

        private bool IsYes(string t)
        {
            t = t.ToLowerInvariant();
            return t == "yes" || t == "start" || t == "goahead" || t == "go ahead" || t == "run";
        }
    }

    // Payload type for MCP command
    public class WallThicknessPromptOptions
    {
        public double MinThicknessMm { get; set; }
        public double WarningThicknessMm { get; set; }
    }
}
