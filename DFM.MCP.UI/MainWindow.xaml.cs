using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using DFM.MCP.Analysis;
using DFM.MCP.Catia;
using DFM.MCP.Core;
using DFM.MCP.Models;

namespace DFM.MCP.UI
{
    public partial class MainWindow : Window
    {
        private readonly McpCommandRouter _router;

        // ================= WALL =================
        private List<DfmResultItem> _wallIssues = new List<DfmResultItem>();
        private int _currentIssueIndex = -1;

        // ================= HOLE DIAMETER =================
        private List<DfmResultItem> _holeIssues = new List<DfmResultItem>();
        private int _currentHoleIndex = -1;

        // ================= HOLE L/D =================
        private List<DfmResultItem> _holeLdIssues = new List<DfmResultItem>();
        private int _currentHoleLdIndex = -1;

        // ================= PROMPT =================
        private readonly PromptSession _promptSession = new PromptSession();
        private readonly PromptToCommandPlanner _promptPlanner = new PromptToCommandPlanner();

        // ================= MODE =================
        private string _activeMode = "WALL"; // WALL / HOLE / HOLE_LD

        // ================= INSIGHT ENGINE =================
        private readonly DfmInsightEngine _insightEngine = new DfmInsightEngine();

        // ===================================================

        private bool _isBusy = false;

        public MainWindow()
        {
            InitializeComponent();

            _router = new McpCommandRouter(new List<IMcpCommandHandler>
            {
                new PingCommandHandler(),
                new ConnectCatiaCommandHandler(),
                new RunWallThicknessCommandHandler(),
                new RunHoleDiameterCommandHandler(),
                new RunHoleLdRatioCommandHandler(),
                new HighlightIssueCommandHandler(),
                new HighlightAllIssuesCommandHandler()
            });

            // 👋 Show welcome message on startup
            Loaded += (s, e) => ShowWelcomeMessage();
        }


        // ================= WINDOW CHROME =================
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // ================= PROMPT ENTRY =================
        private async void RunButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy)
                return;

            var userText = PromptTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(userText))
                return;

            AppendLine($"> {userText}");

            var plan = _promptPlanner.HandleUserText(userText, _promptSession);
            AppendLine($"[DFM] {plan.ReplyText}");

            PromptTextBox.Clear();

            if (plan.CommandToExecute == null)
                return;

            // 🔒 LOCK UI
            SetBusyState(true);

            McpResult result = null;

            await Task.Run(() =>
            {
                result = _router.Route(plan.CommandToExecute);
            });

            if (!result.Success)
            {
                AppendLine($"[ERROR] {result.Message}");
                SetBusyState(false);
                return;
            }

            // Store results (NO UI output yet)
            ApplyResult(plan.CommandToExecute.CommandType, result);

            // ⏳ Show waiting message
            Dispatcher.Invoke(() =>
            {
                ResponseTextBox.Text = "⏳ DFM analysis running… Highlighting issues in CATIA.";

            });

            // 🔴 Highlight ALL issues (blocking step)
            await Task.Run(() =>
            {
                HighlightAllIssues();
            });

            // ✅ NOW show final report
            Dispatcher.Invoke(() =>
            {
                UpdateResultTextWithInsights();
            });

            // 🔓 UNLOCK UI
            SetBusyState(false);
        }







        // ================= OUTPUT HELPERS =================
        private void AppendLine(string text)
        {
            Dispatcher.Invoke(() =>
            {
                ResponseTextBox.AppendText(text + Environment.NewLine);
                ResponseTextBox.ScrollToEnd();
            });
        }


        // ================= RESULT STORAGE =================
        private void ApplyResult(string commandType, McpResult result)
        {
            var issues = result.Data as List<DfmResultItem> ?? new List<DfmResultItem>();

            if (commandType == "RUN_WALL_THICKNESS")
            {
                _wallIssues = issues;
                _currentIssueIndex = _wallIssues.Count > 0 ? 0 : -1;
                _activeMode = "WALL";
                return;
            }

            if (commandType == "RUN_HOLE_DIAMETER")
            {
                _holeIssues = issues;
                _currentHoleIndex = _holeIssues.Count > 0 ? 0 : -1;
                _activeMode = "HOLE";
                return;
            }

            if (commandType == "RUN_HOLE_LD_RATIO")
            {
                _holeLdIssues = issues;
                _currentHoleLdIndex = _holeLdIssues.Count > 0 ? 0 : -1;
                _activeMode = "HOLE_LD";
                return;
            }
        }

        // ================= INSIGHT TEXT =================
        private void UpdateResultTextWithInsights()
        {
            var activeIssues = GetActiveIssues();

            // ===============================
            // HOLE DIAMETER → CLEAN SUMMARY
            // ===============================
            if (_activeMode == "HOLE")
            {
                var sb = new StringBuilder();

                sb.AppendLine("Hole Diameter Analysis");
                sb.AppendLine($"Issues Found: {activeIssues.Count}");
                sb.AppendLine();

                if (activeIssues.Count == 0)
                {
                    sb.AppendLine("No violations found.");
                }
                else
                {
                    sb.AppendLine("Violations:");
                    foreach (var issue in activeIssues)
                    {
                        // Extract only the actual diameter value
                        string diameter = ExtractFirstMmValue(issue.Message);
                        sb.AppendLine($"• {issue.TargetName} → {diameter}");
                    }
                }

                ResponseTextBox.Text = sb.ToString();
                return; // 🔑 stop here (do NOT fall into wall logic)
            }

            // ===============================
            // WALL + L/D → EXISTING LOGIC
            // ===============================
            var report = _insightEngine.GenerateReport(activeIssues);
            var text = new StringBuilder();

            var title = GetActiveTitle();

            text.AppendLine($"{title} Analysis");
            text.AppendLine($"Issues Found: {activeIssues.Count}");
            text.AppendLine($"DFM Score: {report.Score}/100");
            text.AppendLine($"Risk Level: {report.RiskLevel}");

            if (report.RuleCounts?.Count > 0)
            {
                text.AppendLine("\nRule Breakdown:");
                foreach (var kv in report.RuleCounts)
                    text.AppendLine($"• {kv.Key}: {kv.Value}");
            }

            if (report.Insights?.Count > 0)
            {
                text.AppendLine("\nInsights:");
                foreach (var i in report.Insights.Take(3))
                    text.AppendLine($"• {i}");
            }

            if (report.Suggestions?.Count > 0)
            {
                text.AppendLine("\nSuggestions:");
                foreach (var s in report.Suggestions.Take(3))
                    text.AppendLine($"• {s}");
            }

            if (activeIssues.Count > 0)
            {
                text.AppendLine("\nViolations:");
                foreach (var issue in activeIssues.Take(5))
                    text.AppendLine($"• {issue.Message}");
            }

            ResponseTextBox.Text = text.ToString();
        }


        private string ExtractFirstMmValue(string message)
        {
            // Example:
            // "Hole diameter 1.9 mm is below minimum 2.5 mm"
            // → "1.9 mm"

            var match = System.Text.RegularExpressions.Regex.Match(
                message,
                @"(\d+(\.\d+)?)\s*mm");

            return match.Success ? $"{match.Groups[1].Value} mm" : message;
        }


        private void HighlightAllIssues()
        {
            var issues = GetActiveIssues();
            if (issues.Count == 0)
                return;

            foreach (var issue in issues)
            {
                _router.Route(new McpCommand
                {
                    CommandType = "HIGHLIGHT_ISSUE",
                    Payload = issue
                });

                // Small delay so CATIA can visually update
                System.Threading.Thread.Sleep(150);
            }
        }





        // ================= HELPERS =================
        private List<DfmResultItem> GetActiveIssues()
        {
            if (_activeMode == "HOLE") return _holeIssues;
            if (_activeMode == "HOLE_LD") return _holeLdIssues;
            return _wallIssues;
        }

        private int GetActiveIndex()
        {
            if (_activeMode == "HOLE") return _currentHoleIndex;
            if (_activeMode == "HOLE_LD") return _currentHoleLdIndex;
            return _currentIssueIndex;
        }

        private string GetActiveTitle()
        {
            if (_activeMode == "HOLE") return "Hole Diameter";
            if (_activeMode == "HOLE_LD") return "Hole L/D Ratio";
            return "Wall Thickness";
        }


        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void MinButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void HighlightAllCurrentIssues()
        {
            var issues = GetActiveIssues();
            if (issues.Count == 0) return;

            _router.Route(new McpCommand
            {
                CommandType = "HIGHLIGHT_ALL_ISSUES",
                Payload = issues
            });
        }

        private void SetBusyState(bool busy)
        {
            _isBusy = busy;

            Dispatcher.Invoke(() =>
            {
                RunButton.IsEnabled = !busy;
                PromptTextBox.IsEnabled = !busy;
            });
        }

        private void ShowWelcomeMessage()
        {
            var sb = new StringBuilder();

            sb.AppendLine("Hello! 👋");
            sb.AppendLine("I’m Metric Master — your Design for Manufacturing (DFM) assistant.");
            sb.AppendLine();
            sb.AppendLine("How can I help you today?");
            sb.AppendLine("• Analyze the part for DFM");

            ResponseTextBox.Text = sb.ToString();

            // 🔑 VERY IMPORTANT
            _promptSession.Stage = PromptStage.Welcome_WaitForConfirmation;
        }


    }
}
