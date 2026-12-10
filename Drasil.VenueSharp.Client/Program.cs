using System.Text;
using Drasil.VenueSharp.Client.Commands;
using Drasil.VenueSharp.Client.Commands.Config;
using Drasil.VenueSharp.Client.Commands.Data;
using Drasil.VenueSharp.Client.Commands.Session;
using Drasil.VenueSharp.Client.Commands.Symbol;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Drasil.VenueSharp.Client
{
    internal class Program
    {
        static int Main(string[] args)
        {
            DisplayBanner();

            var app = new CommandApp();
            app.Configure(config =>
            {
                config.SetApplicationName("venue-client");

                // Help command (root level)
                config.AddCommand<HelpCommand>("help")
                    .WithDescription("Display help information")
                    .WithExample("help")
                    .WithExample("help", "session")
                    .WithExample("help", "data");

                // Session commands
                config.AddBranch(
                        "session",
                        session =>
                        {
                            session.SetDescription("Manage venue sessions");

                            session
                                .AddCommand<StartCommand>("start")
                                .WithDescription("Start a new session with the venue")
                                .WithExample("session", "start")
                                .WithExample("session", "start", "--venue", "local")
                                .WithExample("session", "start", "--timeout", "30");

                            session
                                .AddCommand<EndCommand>("end")
                                .WithDescription("End an active session")
                                .WithExample("session", "end", "12345")
                                .WithExample("session", "end", "12345", "--venue", "local");
                        }
                    );

                    // Symbol commands
                    config.AddBranch(
                        "symbol",
                        symbol =>
                        {
                            symbol.SetDescription("Subscribe to market data");

                            symbol
                                .AddCommand<SubscribeCommand>("subscribe")
                                .WithDescription("Subscribe to a symbol")
                                .WithExample("symbol", "subscribe", "BTC/USD")
                                .WithExample("symbol", "subscribe", "ETH/USD", "--venue", "local")
                                .WithExample("symbol", "subscribe", "BTC/USD", "--timeout", "30");

                            symbol
                                .AddCommand<UnsubscribeCommand>("unsubscribe")
                                .WithDescription("Unsubscribe from a symbol")
                                .WithExample("symbol", "unsubscribe", "13")
                                .WithExample("symbol", "unsubscribe", "8", "--venue", "local");
                        }
                    );

                    // Data commands
                    config.AddBranch(
                        "data",
                        data =>
                        {
                            data.SetDescription("Listen to market data");

                            data.AddCommand<ListenCommand>("listen")
                                .WithDescription("Listen to real-time market data")
                                .WithExample("data", "listen", "BTC/USD")
                                .WithExample("data", "listen", "BTC/USD", "--duration", "120")
                                .WithExample(
                                    "data",
                                    "listen",
                                    "BTC/USD",
                                    "--show-books",
                                    "--show-trades",
                                    "--show-candles"
                                )
                                .WithExample(
                                    "data",
                                    "listen",
                                    "ETH/USD",
                                    "--venue",
                                    "local",
                                    "--duration",
                                    "60"
                                );
                        }
                    );

                    // Config commands
                    config.AddBranch(
                        "config",
                        cfg =>
                        {
                            cfg.SetDescription("Manage client configuration");

                            cfg.AddCommand<ShowCommand>("show")
                                .WithDescription("Show current configuration")
                                .WithExample("config", "show");

                                        cfg.AddCommand<TestConnectionCommand>("test")
                                            .WithDescription("Test connection to a venue")
                                            .WithExample("config", "test")
                                            .WithExample("config", "test", "--venue", "local");
                                    }
                                );
                            });

            while (true)
            {
                var input = AnsiConsole.Ask<string>("[green]venue-client>[/] ");
                if (string.IsNullOrWhiteSpace(input))
                    continue;

                var trimmed = input.Trim();
                if (
                    trimmed.Equals("exit", StringComparison.OrdinalIgnoreCase)
                    || trimmed.Equals("quit", StringComparison.OrdinalIgnoreCase)
                )
                {
                    AnsiConsole.MarkupLine("[dim]Goodbye![/]");
                    break;
                }

                // Handle help command shorthand
                if (trimmed.Equals("help", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("?", StringComparison.OrdinalIgnoreCase))
                {
                    trimmed = "help";
                }

                // Split input into args (simple split, does not handle quotes)
                var commandArgs = SplitArgs(trimmed);
                try
                {
                    app.Run(commandArgs);
                }
                catch (Exception ex)
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] {ex.Message}");
                    AnsiConsole.MarkupLine("[dim]Type 'help' for available commands[/]");
                }
            }

            return 0;
        }

        static void DisplayBanner()
        {
            var banner = new FigletText("VenueSharp").Centered().Color(Color.Cyan1);

            AnsiConsole.Write(banner);
            AnsiConsole.MarkupLine("[dim]Venue Gateway Client[/]");
            AnsiConsole.MarkupLine("[dim]Type 'help' for available commands or 'exit' to quit[/]");
            AnsiConsole.WriteLine();
        }

        // Simple argument splitter (handles quoted args)
        static string[] SplitArgs(string commandLine)
        {
            var args = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            foreach (var c in commandLine)
            {
                if (c == '\"')
                {
                    inQuotes = !inQuotes;
                }
                else if (char.IsWhiteSpace(c) && !inQuotes)
                {
                    if (current.Length > 0)
                    {
                        args.Add(current.ToString());
                        current.Clear();
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            if (current.Length > 0)
                args.Add(current.ToString());

            return args.ToArray();
        }
    }
}
