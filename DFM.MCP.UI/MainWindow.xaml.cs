using System.Collections.Generic;
using System.Windows;
using DFM.MCP.Core;
using DFM.MCP.Models;
using DFM.MCP.Catia;


namespace DFM.MCP.UI
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly McpCommandRouter _router;
        private List<DfmResultItem> _wallIssues = new List<DfmResultItem>();
        private int _currentIssueIndex = -1;


        public MainWindow()
        {
            InitializeComponent();
            _router = new McpCommandRouter(new List<IMcpCommandHandler>
    {
        new PingCommandHandler(),
        new ConnectCatiaCommandHandler(),
        new RunWallThicknessCommandHandler(),
        new HighlightIssueCommandHandler()   // ✅ added
    });
        }

        private void Ping_Click(object sender, RoutedEventArgs e)
        {
            var result = _router.Route(new McpCommand
            {
                CommandType = "PING"
            });

            ResultText.Text = result.Success
                ? $"✅ {result.Message}"
                : $"❌ {result.Message}";
        }


        private void ConnectCatia_Click(object sender, RoutedEventArgs e)
        {
            var result = _router.Route(new McpCommand
            {
                CommandType = "CONNECT_CATIA"
            });

            ResultText.Text = result.Success
                ? $"✅ {result.Message}"
                : $"❌ {result.Message}";
        }



        private void RunWallThickness_Click(object sender, RoutedEventArgs e)
        {
            var result = _router.Route(new McpCommand
            {
                CommandType = "RUN_WALL_THICKNESS"
            });

            if (!result.Success)
            {
                ResultText.Text = $"❌ {result.Message}";
                return;
            }

            _wallIssues = result.Data as List<DfmResultItem> ?? new List<DfmResultItem>();
            _currentIssueIndex = _wallIssues.Count > 0 ? 0 : -1;

            ResultText.Text = $"Wall Thickness Issues: {_wallIssues.Count}";

            HighlightCurrentIssue();
        }

        private void HighlightCurrentIssue()
        {
            if (_currentIssueIndex < 0 || _currentIssueIndex >= _wallIssues.Count)
                return;

            var issue = _wallIssues[_currentIssueIndex];

            _router.Route(new McpCommand
            {
                CommandType = "HIGHLIGHT_ISSUE",
                Payload = issue
            });

            ResultText.Text =
                $"Issue {_currentIssueIndex + 1}/{_wallIssues.Count}: {issue.Message}";
        }



        private void Next_Click(object sender, RoutedEventArgs e)
        {
            if (_wallIssues.Count == 0) return;

            _currentIssueIndex++;
            if (_currentIssueIndex >= _wallIssues.Count)
                _currentIssueIndex = 0;

            HighlightCurrentIssue();
        }

        private void Previous_Click(object sender, RoutedEventArgs e)
        {
            if (_wallIssues.Count == 0) return;

            _currentIssueIndex--;
            if (_currentIssueIndex < 0)
                _currentIssueIndex = _wallIssues.Count - 1;

            HighlightCurrentIssue();
        }


    }


}
