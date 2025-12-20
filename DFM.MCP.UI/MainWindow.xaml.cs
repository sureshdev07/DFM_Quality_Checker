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
        private string _activeMode = "WALL";
        private List<DfmResultItem> _holeIssues = new List<DfmResultItem>();
        private int _currentHoleIndex = -1;




        public MainWindow()
        {
            InitializeComponent();
            _router = new McpCommandRouter(new List<IMcpCommandHandler>
    {
        new PingCommandHandler(),
        new ConnectCatiaCommandHandler(),
        new RunWallThicknessCommandHandler(),
        new RunHoleDiameterCommandHandler(),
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
            if (_activeMode == "HOLE")
            {
                if (_currentHoleIndex < 0 || _currentHoleIndex >= _holeIssues.Count)
                    return;

                var issue = _holeIssues[_currentHoleIndex];

                _router.Route(new McpCommand { CommandType = "HIGHLIGHT_ISSUE", Payload = issue });

                ResultText.Text = $"Hole Issue {_currentHoleIndex + 1}/{_holeIssues.Count}: {issue.Message}";
                return;
            }

            // Default WALL
            if (_currentIssueIndex < 0 || _currentIssueIndex >= _wallIssues.Count)
                return;

            var wallIssue = _wallIssues[_currentIssueIndex];

            _router.Route(new McpCommand { CommandType = "HIGHLIGHT_ISSUE", Payload = wallIssue });

            ResultText.Text = $"Wall Issue {_currentIssueIndex + 1}/{_wallIssues.Count}: {wallIssue.Message}";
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

            if (_wallIssues.Count == 0) return;
            _currentIssueIndex--;
            if (_currentIssueIndex < 0) _currentIssueIndex = _wallIssues.Count - 1;
            HighlightCurrentIssue();
        }

        private void RunHoleDiameter_Click(object sender, RoutedEventArgs e)
        {
            var result = _router.Route(new McpCommand
            {
                CommandType = "RUN_HOLE_DIAMETER"
            });

            if (!result.Success)
            {
                ResultText.Text = $"❌ {result.Message}";
                return;
            }

            _holeIssues = result.Data as List<DfmResultItem> ?? new List<DfmResultItem>();
            _currentHoleIndex = _holeIssues.Count > 0 ? 0 : -1;
            _activeMode = "HOLE";

            ResultText.Text = $"Hole Diameter Issues: {_holeIssues.Count}";
            HighlightCurrentIssue();
        }



    }


}
