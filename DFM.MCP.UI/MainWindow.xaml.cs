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
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Ping_Click(object sender, RoutedEventArgs e)
        {
            var router = new McpCommandRouter(new List<IMcpCommandHandler>
            {
                    new PingCommandHandler()
            });

            var result = router.Route(new McpCommand { CommandType = "PING" });

            ResultText.Text = result.Success
                ? $"✅ {result.Message}"
                : $"❌ {result.Message}";
        }

        private void ConnectCatia_Click(object sender, RoutedEventArgs e)
        {
            var router = new McpCommandRouter(new List<IMcpCommandHandler>
    {
        new PingCommandHandler(),
        new ConnectCatiaCommandHandler()
    });

            var result = router.Route(new McpCommand
            {
                CommandType = "CONNECT_CATIA"
            });

            ResultText.Text = result.Success
                ? $"✅ {result.Message}"
                : $"❌ {result.Message}";
        }

    }


}
