using System.ComponentModel;
using Drasil.VenueSharp.Messages;
using Drasil.VenueSharp.Client.Services;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Drasil.VenueSharp.Client.Commands.Data
{
    public class ListenCommand : AsyncCommand<ListenCommand.Settings>
    {
        public class Settings : BaseSettings
        {
            [CommandArgument(0, "<SYMBOL>")]
            [Description("Symbol to listen to (e.g., BTC/USD)")]
            public required string Symbol { get; set; }

            [CommandOption("--duration <SECONDS>")]
            [Description("How long to listen in seconds (default: 60)")]
            [DefaultValue(60)]
            public int Duration { get; set; } = 60;

            [CommandOption("--timeout <SECONDS>")]
            [Description("Connection timeout in seconds (default: 10)")]
            [DefaultValue(10)]
            public int Timeout { get; set; } = 10;

            [CommandOption("--show-books")]
            [Description("Display order book updates")]
            [DefaultValue(false)]
            public bool ShowBooks { get; set; }

            [CommandOption("--show-trades")]
            [Description("Display trade updates")]
            [DefaultValue(false)]
            public bool ShowTrades { get; set; }

            [CommandOption("--show-balances")]
            [Description("Display balance updates")]
            [DefaultValue(false)]
            public bool ShowBalances { get; set; }

            [CommandOption("--show-candles")]
            [Description("Display candlestick updates")]
            [DefaultValue(false)]
            public bool ShowCandles { get; set; }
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

                AnsiConsole.Write(
                    new Rule($"[yellow]Listening to {settings.Symbol} on {venueConfig.Name}[/]")
                );
                AnsiConsole.WriteLine();

                await using var client = new VenueClient(venueConfig);

                // Event handlers
                int bookCount = 0;
                int tradeCount = 0;
                int balanceCount = 0;
                int candleCount = 0;
                if (!settings.ShowBooks && !settings.ShowTrades && !settings.ShowCandles)
                {
                    settings.ShowBooks = true;
                    settings.ShowTrades = true;
                    settings.ShowCandles = true;
                }

                if (settings.ShowBooks)
                {
                    client.DepthOfBookReceived += book =>
                    {
                        bookCount++;
                        DisplayOrderBook(book, settings.Symbol);
                    };
                }

                if (settings.ShowTrades)
                {
                    client.TradeReceived += trade =>
                    {
                        tradeCount++;
                        DisplayTrade(trade, settings.Symbol);
                    };
                }

                if (settings.ShowBalances)
                {
                    client.BalanceUpdateReceived += balance =>
                    {
                        balanceCount++;
                        DisplayBalance(balance);
                    };
                }

                if (settings.ShowCandles)
                {
                    client.CandlestickReceived += candle =>
                    {
                        candleCount++;
                        DisplayCandlestick(candle, settings.Symbol);
                    };
                }

                client.Connect();

                // Start session
                var sessionId = await client.StartSessionAsync(
                    TimeSpan.FromSeconds(settings.Timeout)
                );
                if (!sessionId.HasValue)
                {
                    AnsiConsole.MarkupLine("[red]Failed to start session[/]");
                    return 1;
                }

                AnsiConsole.MarkupLine($"[green]✓[/] Session started: {sessionId}");

                // Build subscription types based on user options
                var subscriptionTypes = new List<Drasil.VenueSharp.Messages.SubscriptionType>();
                if (settings.ShowBooks)
                {
                    subscriptionTypes.Add(Drasil.VenueSharp.Messages.SubscriptionType.OrderBook);
                }
                if (settings.ShowTrades)
                {
                    subscriptionTypes.Add(Drasil.VenueSharp.Messages.SubscriptionType.Trades);
                }
                if (settings.ShowCandles)
                {
                    // Default to 1-minute candles; could add option to select timeframe
                    subscriptionTypes.Add(
                        Drasil.VenueSharp.Messages.SubscriptionType.Candlesticks_OneMinute
                    );
                }

                // If no specific subscriptions requested, default to trades
                if (subscriptionTypes.Count == 0)
                {
                    subscriptionTypes.Add(Drasil.VenueSharp.Messages.SubscriptionType.Trades);
                }

                // Subscribe to symbol with specified subscription types
                var instrumentId = await client.SubscribeSymbolAsync(
                    settings.Symbol,
                    TimeSpan.FromSeconds(settings.Timeout),
                    subscriptionTypes.ToArray()
                );
                if (!instrumentId.HasValue)
                {
                    AnsiConsole.MarkupLine("[red]Failed to subscribe to symbol[/]");
                    return 1;
                }

                AnsiConsole.MarkupLine(
                    $"[green]?[/] Subscribed to {settings.Symbol} (InstrumentId: {instrumentId})"
                );
                AnsiConsole.WriteLine();

                // Start listening
                client.StartListening();

                // Progress display
                await AnsiConsole
                    .Progress()
                    .Columns(
                        new TaskDescriptionColumn(),
                        new ProgressBarColumn(),
                        new PercentageColumn(),
                        new RemainingTimeColumn(),
                        new SpinnerColumn()
                    )
                    .StartAsync(async ctx =>
                    {
                        var task = ctx.AddTask($"[green]Listening[/]", maxValue: settings.Duration);

                        for (int i = 0; i < settings.Duration; i++)
                        {
                            await Task.Delay(1000);
                            task.Increment(1);

                            // Update description with counts
                            task.Description =
                                $"[green]Listening[/] (Books: {bookCount}, Trades: {tradeCount}, Candles: {candleCount}, Balances: {balanceCount})";
                        }
                    });

                // End session
                await client.EndSessionAsync(TimeSpan.FromSeconds(settings.Timeout));

                AnsiConsole.WriteLine();
                AnsiConsole.Write(new Rule($"[yellow]Summary[/]"));
                AnsiConsole.MarkupLine($"Books received: {bookCount}");
                AnsiConsole.MarkupLine($"Trades received: {tradeCount}");
                AnsiConsole.MarkupLine($"Candlesticks received: {candleCount}");
                AnsiConsole.MarkupLine($"Balances received: {balanceCount}");

                return 0;
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error: {ex.Message}[/]");
                AnsiConsole.WriteException(ex);
                return 1;
            }
        }

        private void DisplayOrderBook(Drasil.VenueSharp.Messages.DepthOfBookMsg book, string symbol)
        {
            const int SCALAR = 100_000_000;

            var table = new Table();
            table.Border = TableBorder.Rounded;
            table.Title(
                $"[yellow]{symbol} Order Book[/] (SeqId: {book.SeqId}, Bids: {book.BidCount}, Asks: {book.AskCount})"
            );

            table.AddColumn(new TableColumn("[red]Bid Price[/]").RightAligned());
            table.AddColumn(new TableColumn("[red]Bid Qty[/]").RightAligned());
            table.AddColumn(""); // Spacer
            table.AddColumn(new TableColumn("[green]Ask Price[/]").LeftAligned());
            table.AddColumn(new TableColumn("[green]Ask Qty[/]").LeftAligned());

            int maxLevels = Math.Max(book.BidCount, book.AskCount);
            for (int i = 0; i < maxLevels; i++)
            {
                string bidPrice =
                    i < book.BidCount ? $"${book.BidPrice[i] / (decimal)SCALAR:N2}" : "";
                string bidQty =
                    i < book.BidCount ? $"{book.BidQuantity[i] / (decimal)SCALAR:N8}" : "";
                string askPrice =
                    i < book.AskCount ? $"${book.AskPrice[i] / (decimal)SCALAR:N2}" : "";
                string askQty =
                    i < book.AskCount ? $"{book.AskQuantity[i] / (decimal)SCALAR:N8}" : "";

                table.AddRow(bidPrice, bidQty, "?", askPrice, askQty);
            }

            AnsiConsole.Write(table);
            AnsiConsole.WriteLine();
        }

        private void DisplayTrade(Drasil.VenueSharp.Messages.TradeMsg trade, string symbol)
        {
            const int SCALAR = 100_000_000;

            decimal price = trade.Price / (decimal)SCALAR;
            decimal quantity = trade.Quantity / (decimal)SCALAR;
            string side = trade.Side == 0 ? "[green]BUY[/]" : "[red]SELL[/]";

            var timestamp = DateTimeOffset
                .FromUnixTimeMilliseconds((long)trade.Timestamp)
                .ToLocalTime();

            AnsiConsole.MarkupLine(
                $"[dim]{timestamp:HH:mm:ss.fff}[/] {side} {symbol} "
                    + $"[yellow]{quantity:N8}[/] @ [cyan]${price:N2}[/] "
                    + $"[dim](SeqId: {trade.SeqId})[/]"
            );
        }

        private void DisplayBalance(Drasil.VenueSharp.Messages.BalanceUpdateMsg balance)
        {
            const int SCALAR = 100_000_000;

            decimal available = balance.AvailableQuantity / (decimal)SCALAR;
            decimal locked = balance.LockedQuantity / (decimal)SCALAR;
            decimal total = available + locked;

            var timestamp = DateTimeOffset
                .FromUnixTimeMilliseconds(balance.Timestamp)
                .ToLocalTime();

            AnsiConsole.MarkupLine(
                $"[dim]{timestamp:HH:mm:ss.fff}[/] [blue]BALANCE[/] InstrumentId={balance.InstrumentId} "
                    + $"Available: [green]{available:N8}[/] "
                    + $"Locked: [yellow]{locked:N8}[/] "
                    + $"Total: [cyan]{total:N8}[/]"
            );
        }

        private void DisplayCandlestick(Drasil.VenueSharp.Messages.CandlestickMsg candle, string symbol)
        {
            const int SCALAR = 100_000_000;

            decimal open = candle.OpenPrice / (decimal)SCALAR;
            decimal high = candle.HighPrice / (decimal)SCALAR;
            decimal low = candle.LowPrice / (decimal)SCALAR;
            decimal close = candle.ClosePrice / (decimal)SCALAR;
            decimal baseVolume = candle.BaseVolume / (decimal)SCALAR;
            decimal quoteVolume = candle.QuoteVolume / (decimal)SCALAR;

            var startTime = DateTimeOffset.FromUnixTimeMilliseconds(candle.StartTime).ToLocalTime();
            var endTime = DateTimeOffset.FromUnixTimeMilliseconds(candle.EndTime).ToLocalTime();

            string priceChange =
                close > open ? "[green]↑[/]"
                : close < open ? "[red]↓[/]"
                : "[dim]→[/]";
            string changePercent =
                open > 0 ? $"{((close - open) / open * 100):+0.00;-0.00}%" : "0.00%";

            AnsiConsole.MarkupLine(
                $"[dim]{startTime:HH:mm:ss}[/] {priceChange} [yellow]CANDLE[/] {symbol} "
                    + $"O:[cyan]${open:N2}[/] H:[green]${high:N2}[/] L:[red]${low:N2}[/] C:[yellow]${close:N2}[/] "
                    + $"[dim]({changePercent}) Vol: {baseVolume:N4} (SeqId: {candle.SeqId})[/]"
            );
        }
    }
}
