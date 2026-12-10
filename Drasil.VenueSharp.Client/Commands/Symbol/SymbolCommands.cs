using System.ComponentModel;
using Drasil.VenueSharp.Client.Services;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Drasil.VenueSharp.Client.Commands.Symbol
{
    public class SubscribeCommand : AsyncCommand<SubscribeCommand.Settings>
    {
        public class Settings : BaseSettings
        {
            [CommandArgument(0, "<SYMBOL>")]
            [Description("Symbol to subscribe to (e.g., BTC/USD)")]
            public required string Symbol { get; set; }

            [CommandOption("--timeout <SECONDS>")]
            [Description("Timeout in seconds (default: 10)")]
            [DefaultValue(10)]
            public int Timeout { get; set; } = 10;

            [CommandOption("--books")]
            [Description("Subscribe to order books")]
            [DefaultValue(false)]
            public bool Books { get; set; }

            [CommandOption("--trades")]
            [Description("Subscribe to trades")]
            [DefaultValue(false)]
            public bool Trades { get; set; }

            [CommandOption("--candles")]
            [Description("Subscribe to 1-minute candlesticks")]
            [DefaultValue(false)]
            public bool Candles { get; set; }
        }

        public override async Task<int> ExecuteAsync(
            CommandContext context,
            Settings settings,
            CancellationToken cancellationToken
        )
        {
            var configManager = new VenueConfigurationManager();

            try
            {
                var venueConfig = configManager.GetVenue(settings.Venue);
                AnsiConsole.MarkupLine(
                    $"[blue]Subscribing to {settings.Symbol} on {venueConfig.Name} ({venueConfig.Exchange})[/]"
                );

                await using var client = new VenueClient(venueConfig);
                client.Connect();

                // Start session first
                var sessionId = await client.StartSessionAsync(
                    TimeSpan.FromSeconds(settings.Timeout)
                );
                if (!sessionId.HasValue)
                {
                    AnsiConsole.MarkupLine("[red]Failed to start session[/]");
                    return 1;
                }

                // Build subscription types based on options
                var subscriptionTypes = new List<Drasil.VenueSharp.Messages.SubscriptionType>();
                if (settings.Books)
                {
                    subscriptionTypes.Add(Drasil.VenueSharp.Messages.SubscriptionType.OrderBook);
                }
                if (settings.Trades)
                {
                    subscriptionTypes.Add(Drasil.VenueSharp.Messages.SubscriptionType.Trades);
                }
                if (settings.Candles)
                {
                    subscriptionTypes.Add(Drasil.VenueSharp.Messages.SubscriptionType.Candlesticks_OneMinute);
                }

                // Default to all if none specified
                if (subscriptionTypes.Count == 0)
                {
                    subscriptionTypes.Add(Drasil.VenueSharp.Messages.SubscriptionType.OrderBook);
                    subscriptionTypes.Add(Drasil.VenueSharp.Messages.SubscriptionType.Trades);
                }

                // Subscribe to symbol
                var instrumentId = await client.SubscribeSymbolAsync(
                    settings.Symbol,
                    TimeSpan.FromSeconds(settings.Timeout),
                    subscriptionTypes.ToArray()
                );

                if (instrumentId.HasValue)
                {
                    var table = new Table();
                    table.AddColumn("Property");
                    table.AddColumn("Value");
                    table.AddRow("Venue", venueConfig.Name);
                    table.AddRow("Exchange", venueConfig.Exchange);
                    table.AddRow("Symbol", settings.Symbol);
                    table.AddRow("Instrument ID", instrumentId.Value.ToString());
                    table.AddRow("Session ID", sessionId.Value.ToString());
                    table.AddRow("Status", "[green]Subscribed[/]");

                    AnsiConsole.Write(table);
                    AnsiConsole.WriteLine();
                    AnsiConsole.MarkupLine("[dim]Use 'listen' command to see market data[/]");

                    return 0;
                }
                else
                {
                    AnsiConsole.MarkupLine("[red]Failed to subscribe to symbol[/]");
                    return 1;
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error: {ex.Message}[/]");
                return 1;
            }
        }
    }

    public class UnsubscribeCommand : AsyncCommand<UnsubscribeCommand.Settings>
    {
        public class Settings : BaseSettings
        {
            [CommandArgument(0, "<InstrumentId>")]
            [Description("ID of the instrument to unsubscribe from")]
            public required uint InstrumentId { get; set; }

            [CommandOption("--timeout <SECONDS>")]
            [Description("Timeout in seconds (default: 10)")]
            [DefaultValue(10)]
            public int Timeout { get; set; } = 10;
        }

        public override async Task<int> ExecuteAsync(
            CommandContext context,
            Settings settings,
            CancellationToken cancellationToken
        )
        {
            var configManager = new VenueConfigurationManager();

            try
            {
                var venueConfig = configManager.GetVenue(settings.Venue);
                AnsiConsole.MarkupLine(
                    $"[blue]Unsubscribing from {settings.InstrumentId} on {venueConfig.Name} ({venueConfig.Exchange})[/]"
                );

                await using var client = new VenueClient(venueConfig);
                client.Connect();

                // Subscribe to symbol
                var instrumentId = await client.UnsubscribeSymbolAsync(
                    settings.InstrumentId,
                    TimeSpan.FromSeconds(settings.Timeout)
                );

                if (instrumentId.HasValue)
                {
                    var table = new Table();
                    table.AddColumn("Property");
                    table.AddColumn("Value");
                    table.AddRow("Venue", venueConfig.Name);
                    table.AddRow("Exchange", venueConfig.Exchange);
                    table.AddRow("Instrument ID", instrumentId.Value.ToString());
                    table.AddRow("Status", "[green]Unsubscribed[/]");

                    AnsiConsole.Write(table);
                    AnsiConsole.WriteLine();
                    AnsiConsole.MarkupLine("[dim]Use 'listen' command to see market data[/]");

                    return 0;
                }
                else
                {
                    AnsiConsole.MarkupLine("[red]Failed to unsubscribe from instrument[/]");
                    return 1;
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error: {ex.Message}[/]");
                return 1;
            }
        }
    }
}
