using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using DFM.MCP.Analysis;
using DFM.MCP.Catia;
using DFM.MCP.Core;
using DFM.MCP.Models;

namespace DFM.MCP.UI
{
    public partial class MainWindow : Window
    {
        private readonly McpCommandRouter _router;

        // WALL
        private List<DfmResultItem> _wallIssues = new List<DfmResultItem>();
        private int _currentIssueIndex = -1;

        // HOLE DIAMETER
        private List<DfmResultItem> _holeIssues = new List<DfmResultItem>();
        private int _currentHoleIndex = -1;

        // HOLE L/D
        private List<DfmResultItem> _holeLdIssues = new List<DfmResultItem>();
        private int _currentHoleLdIndex = -1;

        private readonly PromptSession _promptSession = new PromptSession();
        private readonly PromptToCommandPlanner _promptPlanner = new PromptToCommandPlanner();


        // Active mode
        private string _activeMode = "WALL"; // WALL / HOLE / HOLE_LD

        // Insight Engine (AI Brain - deterministic)
        private readonly DfmInsightEngine _insightEngine = new DfmInsightEngine();

        private readonly PromptToCommandPlanner _planner = new PromptToCommandPlanner();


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
                new HighlightIssueCommandHandler()
            });
        }

        private void Ping_Click(object sender, RoutedEventArgs e)
        {
            var result = _router.Route(new McpCommand { CommandType = "PING" });

            ResultText.Text = result.Success
                ? $"✅ {result.Message}"
                : $"❌ {result.Message}";
        }

        private void ConnectCatia_Click(object sender, RoutedEventArgs e)
        {
            var result = _router.Route(new McpCommand { CommandType = "CONNECT_CATIA" });

            ResultText.Text = result.Success
                ? $"✅ {result.Message}"
                : $"❌ {result.Message}";
        }

        private void RunWallThickness_Click(object sender, RoutedEventArgs e)
        {
            var result = _router.Route(new McpCommand { CommandType = "RUN_WALL_THICKNESS" });

            if (!result.Success)
            {
                ResultText.Text = $"❌ {result.Message}";
                return;
            }

            _wallIssues = result.Data as List<DfmResultItem> ?? new List<DfmResultItem>();
            _currentIssueIndex = _wallIssues.Count > 0 ? 0 : -1;
            _activeMode = "WALL";

            HighlightCurrentIssue();
            UpdateResultTextWithInsights();
        }

        private void RunHoleDiameter_Click(object sender, RoutedEventArgs e)
        {
            var result = _router.Route(new McpCommand { CommandType = "RUN_HOLE_DIAMETER" });

            if (!result.Success)
            {
                ResultText.Text = $"❌ {result.Message}";
                return;
            }

            _holeIssues = result.Data as List<DfmResultItem> ?? new List<DfmResultItem>();
            _currentHoleIndex = _holeIssues.Count > 0 ? 0 : -1;
            _activeMode = "HOLE";

            HighlightCurrentIssue();
            UpdateResultTextWithInsights();
        }

        private void RunHoleLdRatio_Click(object sender, RoutedEventArgs e)
        {
            var result = _router.Route(new McpCommand { CommandType = "RUN_HOLE_LD_RATIO" });

            if (!result.Success)
            {
                ResultText.Text = $"❌ {result.Message}";
                return;
            }

            _holeLdIssues = result.Data as List<DfmResultItem> ?? new List<DfmResultItem>();
            _currentHoleLdIndex = _holeLdIssues.Count > 0 ? 0 : -1;
            _activeMode = "HOLE_LD";

            HighlightCurrentIssue();
            UpdateResultTextWithInsights();
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            if (_activeMode == "HOLE")
            {
                if (_holeIssues.Count == 0) return;
                _currentHoleIndex = (_currentHoleIndex + 1) % _holeIssues.Count;
                HighlightCurrentIssue();
                return;
            }

            if (_activeMode == "HOLE_LD")
            {
                if (_holeLdIssues.Count == 0) return;
                _currentHoleLdIndex = (_currentHoleLdIndex + 1) % _holeLdIssues.Count;
                HighlightCurrentIssue();
                return;
            }

            // ✅ WALL
            if (_wallIssues.Count == 0) return;
            _currentIssueIndex = (_currentIssueIndex + 1) % _wallIssues.Count;
            HighlightCurrentIssue();
        }


        private void Previous_Click(object sender, RoutedEventArgs e)
        {
            if (_activeMode == "HOLE")
            {
                if (_holeIssues.Count == 0) return;
                _currentHoleIndex--;
                if (_currentHoleIndex < 0) _currentHoleIndex = _holeIssues.Count - 1;
                HighlightCurrentIssue();
                return;
            }

            if (_activeMode == "HOLE_LD")
            {
                if (_holeLdIssues.Count == 0) return;
                _currentHoleLdIndex--;
                if (_currentHoleLdIndex < 0) _currentHoleLdIndex = _holeLdIssues.Count - 1;
                HighlightCurrentIssue();
                return;
            }

            // ✅ WALL
            if (_wallIssues.Count == 0) return;
            _currentIssueIndex--;
            if (_currentIssueIndex < 0) _currentIssueIndex = _wallIssues.Count - 1;
            HighlightCurrentIssue();
        }


        private void HighlightCurrentIssue()
        {
            var activeIssues = GetActiveIssues();
            var idx = GetActiveIndex();

            if (activeIssues.Count == 0 || idx < 0 || idx >= activeIssues.Count)
                return;

            var issue = activeIssues[idx];

            // ✅ UI only calls MCP command (no CATIA code here)
            _router.Route(new McpCommand
            {
                CommandType = "HIGHLIGHT_ISSUE",
                Payload = issue
            });
        }

        private List<DfmResultItem> GetActiveIssues()
        {
            if (_activeMode == "HOLE") return _holeIssues;
            if (_activeMode == "HOLE_LD") return _holeLdIssues;
            return _wallIssues; // default WALL
        }

        private int GetActiveIndex()
        {
            if (_activeMode == "HOLE") return _currentHoleIndex;
            if (_activeMode == "HOLE_LD") return _currentHoleLdIndex;
            return _currentIssueIndex; // default WALL
        }

        private string GetActiveTitle()
        {
            if (_activeMode == "HOLE") return "Hole Diameter";
            if (_activeMode == "HOLE_LD") return "Hole L/D";
            return "Wall Thickness";
        }

        private void UpdateResultTextWithInsights()
        {
            var activeIssues = GetActiveIssues();
            var idx = GetActiveIndex();
            var title = GetActiveTitle();

            var report = _insightEngine.GenerateReport(activeIssues);

            var sb = new StringBuilder();

            sb.AppendLine($"{title} Issues: {activeIssues.Count}");
            sb.AppendLine($"DFM Score: {report.Score}/100");
            sb.AppendLine($"Risk: {report.RiskLevel}");

            if (report.RuleCounts != null && report.RuleCounts.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Rule Counts:");
                foreach (var kv in report.RuleCounts)
                    sb.AppendLine($"- {kv.Key}: {kv.Value}");
            }

            if (report.Insights != null && report.Insights.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Insights:");
                foreach (var line in report.Insights.Take(3))
                    sb.AppendLine($"- {line}");
            }

            if (report.Suggestions != null && report.Suggestions.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Suggestions:");
                foreach (var line in report.Suggestions.Take(3))
                    sb.AppendLine($"- {line}");
            }

            // Show current issue message
            if (activeIssues.Count > 0 && idx >= 0 && idx < activeIssues.Count)
            {
                var issue = activeIssues[idx];
                sb.AppendLine();
                sb.AppendLine($"Issue {idx + 1}/{activeIssues.Count}: {issue.Message}");
            }

            ResultText.Text = sb.ToString();
        }

        private void RunPrompt_Click(object sender, RoutedEventArgs e)
        {
            // 1) Read user prompt text from TextBox
            var userText = PromptTextBox.Text;   // <-- use your textbox name here

            // 2) Ask planner what to do next
            var plan = _promptPlanner.HandleUserText(userText, _promptSession);

            // 3) Always show planner reply
            ResultText.Text = plan.Success ? plan.ReplyText : $"❌ {plan.ReplyText}";

            // 4) If planner produced a command => execute using MCP router
            if (plan.CommandToExecute == null)
                return;

            var result = _router.Route(plan.CommandToExecute);

            if (!result.Success)
            {
                ResultText.Text = $"❌ {result.Message}";
                return;
            }

            // 5) If command was wall thickness, store results and highlight
            if (plan.CommandToExecute.CommandType == "RUN_WALL_THICKNESS")
            {
                _wallIssues = result.Data as List<DfmResultItem> ?? new List<DfmResultItem>();
                _currentIssueIndex = _wallIssues.Count > 0 ? 0 : -1;
                _activeMode = "WALL";

                ResultText.Text = $"Wall Thickness Issues: {_wallIssues.Count}";
                HighlightCurrentIssue();
            }

            // Later we will add same block for Hole Dia + Hole L/D
        }


        private void ApplyResult(string commandType, McpResult result)
        {
            var issues = result.Data as List<DfmResultItem> ?? new List<DfmResultItem>();

            if (commandType == "RUN_WALL_THICKNESS")
            {
                _wallIssues = issues;
                _currentIssueIndex = _wallIssues.Count > 0 ? 0 : -1;
                _activeMode = "WALL";
                ResultText.Text = $"Wall Thickness Issues: {_wallIssues.Count}";
                return;
            }

            if (commandType == "RUN_HOLE_DIAMETER")
            {
                _holeIssues = issues;
                _currentHoleIndex = _holeIssues.Count > 0 ? 0 : -1;
                _activeMode = "HOLE";
                ResultText.Text = $"Hole Diameter Issues: {_holeIssues.Count}";
                return;
            }

            if (commandType == "RUN_HOLE_LD_RATIO")
            {
                _holeLdIssues = issues;
                _currentHoleLdIndex = _holeLdIssues.Count > 0 ? 0 : -1;
                _activeMode = "HOLE_LD";
                ResultText.Text = $"Hole L/D Issues: {_holeLdIssues.Count}";
                return;
            }
        }

    }
}
