using System.Diagnostics;
using CrossExchange.Doyen.Models;
using CrossExchange.Models;
using CrossExchange.Models.Enums;

namespace CrossExchange.Doyen.Test;

/// <summary>
/// Runs the real DoyenExchange against a live Doyen sim gateway through the ICrossExchangeClient adapter.
/// Start the gateway in Development mode (synthetic feed, dev auth) and set DOYEN_SIM_URL to enable.
/// </summary>
[TestClass]
public sealed class DoyenSimIntegrationTests
{
    private sealed class ConsoleSink : Serilog.Core.ILogEventSink
    {
        public void Emit(Serilog.Events.LogEvent e) => Console.WriteLine($"[{e.Level}] {e.RenderMessage()} {e.Exception}");
    }

    [ClassInitialize]
    public static void Init(TestContext _)
    {
        Serilog.Log.Logger = new Serilog.LoggerConfiguration().MinimumLevel.Information().WriteTo.Sink(new ConsoleSink()).CreateLogger();
        // Normally loaded at login.
        Controllers.ConfigurationController.Instance.SymbolConfiguration ??= new DoyenUserSymbolConfiguration();
    }

    [TestMethod]
    public async Task SimAccount_StreamsMarketData_AndTrades()
    {
        if (Environment.GetEnvironmentVariable("DOYEN_SIM_URL") is not { Length: > 0 })
            Assert.Inconclusive("Set DOYEN_SIM_URL to a running sim gateway to run this test.");
        Environment.SetEnvironmentVariable("DOYEN_SIM_TOKEN", "it-" + Guid.NewGuid().ToString("N")); // Fresh dev user.

        var account = new DoyenAccount
        {
            AccountName = "Doyen Sim", Exchange = CEExchangeType.Simulated, Enabled = true, GetSymbols = true,
            OrderBookEnabled = true, TimeSalesEnabled = true, ChartingEnabled = true, TradingEnabled = true,
        };
        using var exchange = new DoyenExchange(account);
        CEBook? lastBook = null;
        int books = 0, trades = 0, candles = 0, fills = 0, orderUpdates = 0;
        exchange.OrderBookUpdateEvent += b => { lastBook = b; books++; };
        exchange.RawTradeUpdateEvent += _ => trades++;
        exchange.CandlestickUpdateEvent += _ => candles++;
        exchange.UserTradeReceivedEvent += _ => fills++;
        exchange.UserOrderUpdatedEvent += _ => orderUpdates++;

        Assert.IsTrue(await exchange.InitializeNew(account), "InitializeNew failed");
        Assert.IsTrue(exchange.SymbolQuotesTable.Count > 0, "No symbols loaded");

        await exchange.SubscribeOrderBookAsync("BTC-USDT");
        await exchange.SubscribeTradesAsync("BTC-USDT");
        await exchange.SubscribeCandlesAsync("BTC-USDT", 60);
        await WaitFor(() => books > 0 && trades > 0 && candles > 0, "market data");

        var price = Math.Round(lastBook!.BestAsk * 1.01m, 1);
        var order = await exchange.SendOrder(new DoyenOrder { Symbol = "BTC-USDT", Side = "Buy", Price = price, Size = 0.01m });
        Assert.AreEqual(CEOrderStatus.Filled, order.Status, $"Order not filled: {order}");
        await WaitFor(() => fills > 0 && orderUpdates > 0, "fill and order events");
        await WaitFor(() => exchange.Balances.ContainsKey("USDT"), "USDT balance");

        Console.WriteLine($"books={books} trades={trades} candles={candles} fills={fills} orders={orderUpdates} usdt={exchange.Balances["USDT"].Total}");
    }

    private static async Task WaitFor(Func<bool> condition, string what)
    {
        var sw = Stopwatch.StartNew();
        while (!condition())
        {
            if (sw.Elapsed > TimeSpan.FromSeconds(10)) Assert.Fail($"Timed out waiting for {what}");
            await Task.Delay(50);
        }
    }
}
