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
            var userText = PromptTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(userText))
                return;

            AppendLine($"> {userText}");

            var plan = _promptPlanner.HandleUserText(userText, _promptSession);
            AppendLine($"[DFM] {plan.ReplyText}");

            if (plan.CommandToExecute == null)
            {
                PromptTextBox.Clear();
                return;
            }

            // 🔒 BUSY START
            SetBusyState(true);
            AppendLine("[DFM] Working... analyzing and highlighting issues. Please wait.");

            McpResult result = null;

            // 1️⃣ Run analysis in background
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

            // 2️⃣ Store results (no UI update yet)
            ApplyResult(plan.CommandToExecute.CommandType, result);

            // 3️⃣ Highlight ALL issues (UI thread – CATIA COM safe)
            await Dispatcher.InvokeAsync(() =>
            {
                HighlightAllIssues();
            });

            // 4️⃣ Now everything is REALLY done
            AppendLine("[DFM] Highlighting completed.");

            // 5️⃣ Show final report
            UpdateResultTextWithInsights();

            // 🔓 BUSY END
            SetBusyState(false);

            PromptTextBox.Clear();
        }






        // ================= OUTPUT HELPERS =================
        private void AppendLine(string text)
        {
            ResponseTextBox.AppendText(text + "\n");
            ResponseTextBox.ScrollToEnd();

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
            var idx = GetActiveIndex();
            var title = GetActiveTitle();

            var report = _insightEngine.GenerateReport(activeIssues);

            var sb = new StringBuilder();

            sb.AppendLine($"{title} Analysis");
            sb.AppendLine($"Issues Found: {activeIssues.Count}");
            sb.AppendLine($"DFM Score: {report.Score}/100");
            sb.AppendLine($"Risk Level: {report.RiskLevel}");

            if (report.RuleCounts?.Count > 0)
            {
                sb.AppendLine("\nRule Breakdown:");
                foreach (var kv in report.RuleCounts)
                    sb.AppendLine($"• {kv.Key}: {kv.Value}");
            }

            if (report.Insights?.Count > 0)
            {
                sb.AppendLine("\nInsights:");
                foreach (var i in report.Insights.Take(3))
                    sb.AppendLine($"• {i}");
            }

            if (report.Suggestions?.Count > 0)
            {
                sb.AppendLine("\nSuggestions:");
                foreach (var s in report.Suggestions.Take(3))
                    sb.AppendLine($"• {s}");
            }

            if (activeIssues.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Violations:");
                foreach (var issue in activeIssues.Take(5))
                    sb.AppendLine($"• {issue.Message}");
            }


            //if (activeIssues.Count > 0 && idx >= 0 && idx < activeIssues.Count)
            //{
            //    sb.AppendLine($"\nIssue {idx + 1}/{activeIssues.Count}:");
            //    sb.AppendLine(activeIssues[idx].Message);
            //}

            ResponseTextBox.Text = sb.ToString();

        }

        // ================= HIGHLIGHT =================
        //private void HighlightCurrentIssue()
        //{
        //    var issues = GetActiveIssues();
        //    var idx = GetActiveIndex();

        //    if (issues.Count == 0 || idx < 0 || idx >= issues.Count)
        //        return;

        //    _router.Route(new McpCommand
        //    {
        //        CommandType = "HIGHLIGHT_ISSUE",
        //        Payload = issues[idx]
        //    });
        //}

        private void HighlightAllIssues()
        {
            var issues = GetActiveIssues();

            foreach (var issue in issues)
            {
                _router.Route(new McpCommand
                {
                    CommandType = "HIGHLIGHT_ISSUE",
                    Payload = issue
                });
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

        private void SetBusyState(bool isBusy)
        {
            RunButton.IsEnabled = !isBusy;
            PromptTextBox.IsEnabled = !isBusy;

            Mouse.OverrideCursor = isBusy ? Cursors.Wait : null;
        }


    }
}
