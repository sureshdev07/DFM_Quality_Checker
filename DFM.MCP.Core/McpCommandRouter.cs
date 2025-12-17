using System;
using System.Collections.Generic;
using System.Linq;
using DFM.MCP.Models;

namespace DFM.MCP.Core
{
    public class McpCommandRouter
    {
        private readonly Dictionary<string, IMcpCommandHandler> _handlers;

        public McpCommandRouter(IEnumerable<IMcpCommandHandler> handlers)
        {
            if (handlers == null) throw new ArgumentNullException(nameof(handlers));
            _handlers = handlers.ToDictionary(h => h.CommandType, StringComparer.OrdinalIgnoreCase);
        }

        public McpResult Route(McpCommand command)
        {
            if (command == null)
            {
                return new McpResult { Success = false, Message = "Command is null" };
            }

            if (string.IsNullOrWhiteSpace(command.CommandType))
            {
                return new McpResult { Success = false, Message = "CommandType is empty" };
            }

            if (!_handlers.TryGetValue(command.CommandType, out var handler))
            {
                return new McpResult
                {
                    Success = false,
                    Message = $"No handler registered for command: {command.CommandType}"
                };
            }

            return handler.Execute(command);
        }
    }
}
