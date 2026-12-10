/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */

using System.ComponentModel;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Drasil.VenueSharp.Client.Commands
{
    public class HelpCommand : Command<HelpCommand.Settings>
    {
        public class Settings : CommandSettings
        {
            [CommandArgument(0, "[COMMAND]")]
            [Description("Specific command to get help for")]
            public string? Command { get; set; }
        }

        public override int Execute(
            CommandContext context,
            Settings settings,
            CancellationToken cancellationToken
        )
        {
            if (!string.IsNullOrWhiteSpace(settings.Command))
            {
                DisplayCommandHelp(settings.Command);
            }
            else
            {
                DisplayAllCommands();
            }

            return 0;
        }

        private void DisplayAllCommands()
        {
            var panel = new Panel(
                new Markup(
                    "[yellow]VenueSharp Client - Available Commands[/]\n\n"
                        + "[cyan]Session Management:[/]\n"
                        + "  [green]session start[/]              Start a new session with the venue\n"
                        + "  [green]session end[/] <SESSION_ID>   End an active session\n\n"
                        + "[cyan]Symbol Subscription:[/]\n"
                        + "  [green]symbol subscribe[/] <SYMBOL>    Subscribe to market data for a symbol\n"
                        + "  [green]symbol unsubscribe[/] <ID>      Unsubscribe from an instrument\n\n"
                        + "[cyan]Market Data:[/]\n"
                        + "  [green]data listen[/] <SYMBOL>         Listen to real-time market data\n"
                        + "    Options:\n"
                        + "      --show-books             Display order book updates\n"
                        + "      --show-trades            Display trade updates (default: true)\n"
                        + "      --show-candles           Display candlestick updates\n"
                        + "      --show-balances          Display balance updates\n"
                        + "      --duration <SECONDS>     How long to listen (default: 60)\n\n"
                        + "[cyan]Configuration:[/]\n"
                        + "  [green]config show[/]                 Show current configuration\n"
                        + "  [green]config test[/]                 Test connection to a venue\n\n"
                        + "[cyan]General:[/]\n"
                        + "  [green]help[/] COMMAND              Display this help or help for a specific command\n"
                        + "  [green]exit[/] / [green]quit[/]                 Exit the client\n\n"
                        + "[cyan]Global Options:[/]\n"
                        + "  --venue <NAME>            Venue name (default: local)\n"
                        + "  --timeout <SECONDS>       Request timeout (default: 10)\n\n"
                        + "[dim]Examples:[/]\n"
                        + "  venue-client> [green]session start[/]\n"
                        + "  venue-client> [green]symbol subscribe BTCUSD[/]\n"
                        + "  venue-client> [green]data listen BTCUSD --show-books --show-candles --duration 120[/]\n"
                        + "  venue-client> [green]help session[/]"
                )
            );

            panel.Header = new PanelHeader("[bold yellow]Help[/]");
            panel.Border = BoxBorder.Rounded;
            panel.BorderStyle = new Style(Color.Yellow);

            AnsiConsole.Write(panel);
        }

        private void DisplayCommandHelp(string command)
        {
            var helpText = command.ToLower() switch
            {
                "session" or "session start" or "session end" => "[yellow]Session Commands[/]\n\n"
                    + "[green]session start[/]\n"
                    + "  Start a new trading session with the venue.\n"
                    + "  Options:\n"
                    + "    --venue <NAME>     Venue to connect to (default: local)\n"
                    + "    --timeout <SEC>    Connection timeout (default: 10)\n\n"
                    + "[green]session end[/] <SESSION_ID>\n"
                    + "  End an active session.\n"
                    + "  Arguments:\n"
                    + "    SESSION_ID         The session ID to end\n"
                    + "  Options:\n"
                    + "    --venue <NAME>     Venue name (default: local)\n"
                    + "    --timeout <SEC>    Request timeout (default: 10)",

                "symbol" or "symbol subscribe" or "symbol unsubscribe" =>
                    "[yellow]Symbol Commands[/]\n\n"
                        + "[green]symbol subscribe[/] <SYMBOL>\n"
                        + "  Subscribe to market data for a symbol.\n"
                        + "  Arguments:\n"
                        + "    SYMBOL             Symbol to subscribe to (e.g., BTCUSD, ETHUSD)\n"
                        + "  Options:\n"
                        + "    --venue <NAME>     Venue name (default: local)\n"
                        + "    --timeout <SEC>    Request timeout (default: 10)\n\n"
                        + "[green]symbol unsubscribe[/] <INSTRUMENT_ID>\n"
                        + "  Unsubscribe from market data.\n"
                        + "  Arguments:\n"
                        + "    INSTRUMENT_ID      The instrument ID to unsubscribe from",

                "data" or "data listen" => "[yellow]Data Commands[/]\n\n"
                    + "[green]data listen[/] <SYMBOL>\n"
                    + "  Listen to real-time market data for a symbol.\n"
                    + "  Arguments:\n"
                    + "    SYMBOL                Symbol to listen to (e.g., BTCUSD)\n"
                    + "  Options:\n"
                    + "    --show-books          Display order book updates\n"
                    + "    --show-trades         Display trade updates (default: true)\n"
                    + "    --show-candles        Display candlestick updates\n"
                    + "    --show-balances       Display balance updates\n"
                    + "    --duration <SEC>      How long to listen (default: 60)\n"
                    + "    --venue <NAME>        Venue name (default: local)\n"
                    + "    --timeout <SEC>       Request timeout (default: 10)",

                "config" or "config show" or "config test" =>
                    "[yellow]Configuration Commands[/]\n\n"
                        + "[green]config show[/]\n"
                        + "  Display the current client configuration.\n\n"
                        + "[green]config test[/]\n"
                        + "  Test connection to a configured venue.\n"
                        + "  Options:\n"
                        + "    --venue <NAME>     Venue to test (default: local)",

                _ => $"[red]Unknown command: {command}[/]\n"
                    + "Type [green]help[/] to see all available commands.",
            };

            var panel = new Panel(new Markup(helpText));
            panel.Header = new PanelHeader($"[bold yellow]Help: {command}[/]");
            panel.Border = BoxBorder.Rounded;
            panel.BorderStyle = new Style(Color.Yellow);

            AnsiConsole.Write(panel);
        }
    }
}
