using System.Diagnostics;
using System.Net.WebSockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using ExchangeSharp;

namespace CrossExchange.Crypto.Exchange
{
  /// <summary>
  /// Generic implementations of CrossExchangeClient for ExchangeSharp exchanges.
  /// </summary>
  public class CrossExchangeClientXS : ICrossExchangeClient
  {
    public event OnOrderReceived? OnUserOrderReceivedEvent;
    public delegate void OnOrderReceived(CEOrder order);

    public event OnTradeReceived? OnUserTradeReceivedEvent;
    public delegate void OnTradeReceived(CETrade trade);

    public bool OrderIdIsClientOrderId { get; protected set; }

    public CEExchangeType Exchange
    {
      get { return Configuration.Name; }
    }
    public CEExchange Configuration { get; set; } = new();

    protected IExchangeAPI _client;

    private int _clientOrderIncrementor;
    private int _clientOrderId => Interlocked.Increment(ref _clientOrderIncrementor);

    private readonly Dictionary<string, CEBook> _orderBooks = [];

    private readonly Dictionary<string, CEQuote> _symbols = [];

    public virtual async Task<bool> Initialize()
    {
      throw new NotImplementedException();
    }

    public bool TryLoadAPIKeys()
    {
      if (Configuration.PublicAPIKey != null && Configuration.PrivateAPIKey != null)
      {
        _client.LoadAPIKeysUnsecure(
            Configuration.PublicAPIKey,
            Configuration.PrivateAPIKey
        );
        return true;
      }
      return false;
    }

    public async Task<Dictionary<string, CEQuote>> GetSymbolsAsync()
    {
      if (_symbols == null || _symbols.Count == 0)
      {
        var content = await _client.GetTickersAsync();
        var quotes = content
            .GroupBy(t => t.Key)
            .Select(t => new CEQuote()
            {
              Exchange = Exchange,
              Symbol = t.Key,
              Ask = t.Average(t => t.Value.Ask),
              Bid = t.Average(t => t.Value.Bid),
              Last = t.Average(t => t.Value.Last),
            });
        foreach (var quote in quotes)
        {
          _symbols![quote.Symbol] = quote;
        }
      }
      return _symbols!;
    }

    public virtual ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
    {
      throw new NotImplementedException();
    }

    public virtual ICEPublicWebSocket GetPublicWebsocket()
    {
      throw new NotImplementedException();
    }

    public async Task<Dictionary<string, decimal>> GetFeesAsync()
    {
      return await _client.GetFeesAync();
    }

    public CEBook GetOrCreateOrderBook(ExchangeOrderBook data, string? symbolOverride = null)
    {
      string symbol = symbolOverride ?? data.MarketSymbol;

      if (!_orderBooks.TryGetValue(symbol, out var orderBook))
      {
        orderBook = new CEBook(Configuration.Name)
        {
          Symbol = symbol,
          Exchange = Exchange,
          Asks = [],
          Bids = []
        };
        _orderBooks[symbol] = orderBook;
      }
      foreach (var ask in data.Asks)
      {
        orderBook.AddOrUpdateAsk(
            Configuration.Name,
            symbol,
            ask.Value.Price,
            ask.Value.Amount
        );
      }
      foreach (var bid in data.Bids)
      {
        orderBook.AddOrUpdateBid(
            Configuration.Name,
            symbol,
            bid.Value.Price,
            bid.Value.Amount
        );
      }

      return orderBook;
    }

    public async Task<CEBook> GetOrderBook(string symbol, decimal levelSize, int maxLevels)
    {
      ExchangeOrderBook data = await _client.GetOrderBookAsync(symbol, maxLevels);
      return GetOrCreateOrderBook(data, symbol);
    }

    public async Task<CEOrder> SendOrder(
        string symbol,
        CEOrderSide side,
        decimal price,
        decimal amount,
        CEOrderType orderType = CEOrderType.Limit,
        decimal? stopPrice = null,
        bool postOnly = false
    )
    {
      var order = new ExchangeOrderRequest();
      order.IsBuy = side == CEOrderSide.BuyOpen;
      order.OrderType = GetExchangeOrderType(orderType);
      if (stopPrice.HasValue)
      {
        order.StopPrice = stopPrice.Value;
      }
      order.IsPostOnly = postOnly;
      order.ClientOrderId = _clientOrderId.ToString();
      order.MarketSymbol = symbol;
      order.Amount = amount;
      order.Price = price;
      ExchangeOrderResult result = await _client.PlaceOrderAsync(order);
      if (OrderIdIsClientOrderId)
      {
        result.ClientOrderId = result.OrderId;
      }
      return new CEOrder()
      {
        Exchange = Exchange,
        OrderId = result.OrderId,
        ClientOrderId = result.ClientOrderId,
        Symbol = order.MarketSymbol,
        TimeStamp = DateTime.UtcNow,
        Status = CEOrderStatus.Opening,
        Price = price,
        Side = side,
        Size = amount,
      };
    }

    private ExchangeSharp.OrderType GetExchangeOrderType(CEOrderType orderType)
    {
      return orderType switch
      {
        CEOrderType.Limit => ExchangeSharp.OrderType.Limit,
        CEOrderType.Market => ExchangeSharp.OrderType.Market,
        CEOrderType.Stop => ExchangeSharp.OrderType.Stop,
        _ => throw new NotSupportedException($"Order type {orderType} is not supported."),
      };
    }

    public async Task<CEOrder> AmendOrder(string clientOrderId, decimal price, decimal amount)
    {
      var order = new ExchangeOrderRequest();
      order.ClientOrderId = clientOrderId;
      order.Amount = amount;
      order.Price = price;
      ExchangeOrderResult result = await _client.AmendOrderAsync(order);
      return new CEOrder()
      {
        Exchange = Exchange,
        OrderId = result.OrderId,
        ClientOrderId = result.ClientOrderId,
        Symbol = order.MarketSymbol,
        TimeStamp = DateTime.UtcNow,
        Price = price,
        Side = result.IsBuy
              ? Models.Enums.CEOrderSide.BuyOpen
              : Models.Enums.CEOrderSide.SellClose,
        Size = amount,
      };
    }

    public async Task<bool> IsOrderOpen(string symbol)
    {
      return (await _client.GetOpenOrderDetailsAsync(symbol)).Any();
    }

    public async Task CancelOrder(string orderId, string marketSymbol)
    {
      await _client.CancelOrderAsync(orderId, marketSymbol);
    }

    public async Task<bool> CancelOrder(string orderId)
    {
      try
      {
        await _client.CancelOrderAsync(orderId);
        return true;
      }
      catch
      {
        return false;
      }
    }

    public async Task CancelAllOrders()
    {
      var data = await GetOpenOrdersAsync();
      foreach (var order in data)
      {
        await CancelOrder(order.OrderId, order.Symbol);
      }
    }

    public virtual async Task<WebSocket> GetUserDataWebSocketAsync(
        CancellationTokenSource? cancellationTokenSource = null
    )
    {
      throw new NotImplementedException();
    }

    public virtual async Task<WebSocket> GetOrderBookWebSocketAsnyc(
        CancellationToken? cancellationTokenSource = null
    )
    {
      throw new NotImplementedException();
    }

    internal void PostOrderEvent(CEOrder order)
    {
      OnUserOrderReceivedEvent?.Invoke(order);
    }

    internal void PostTradeEvent(CETrade trade)
    {
      OnUserTradeReceivedEvent?.Invoke(trade);
    }

    public async Task<IWebSocket> GetOrderBookWebSocketAsync(
        string symbol,
        Action<ExchangeOrderBook> callback,
        int depth = 20
    )
    {
      return await _client.GetFullOrderBookWebSocketAsync(
          Exchange.ToString(),
          callback,
          depth,
          symbol
      );
    }

    public async Task<IWebSocket> GetOpenOrdersWebSocketAsync(
        Action<ExchangeOrderResult> callback
    )
    {
      return await _client.GetOrderDetailsWebSocketAsync(callback);
    }

    public async Task<IWebSocket> GetCompleteOrdersWebSocketAsync(
        Action<ExchangeOrderResult> callback
    )
    {
      return await _client.GetCompletedOrderDetailsWebSocketAsync(callback);
    }

    public async Task<IWebSocket> GetOrdersWebSocketAsync(Action<ExchangeOrderResult> callback)
    {
      return await _client.GetOrderDetailsWebSocketAsync(callback);
    }

    public async Task<IWebSocket> GetPositionsWebSocketAsync(Action<ExchangePosition> callback)
    {
      return await _client.GetPositionsWebSocketAsync(callback);
    }

    public async Task<IWebSocket> GetUserDataCallback(Action<object> callback)
    {
      return await _client.GetUserDataWebSocketAsync(callback);
    }

    public async Task<IWebSocket> GetTradesWebSocketAsync(
        string symbol,
        Func<KeyValuePair<string, ExchangeTrade>, Task> callback
    )
    {
      return await _client.GetTradesWebSocketAsync(callback, symbol);
    }

    public string GetNormalizedSymbol(string symbol)
    {
      return _client.NormalizeMarketSymbol(symbol);
    }

    public async Task<string> GetExchangeSymbolFromGlobalSymbol(string symbol)
    {
      return await _client.GlobalMarketSymbolToExchangeMarketSymbolAsync(symbol);
    }

    public async Task<string> GetGlobalSymbolFromExchangeSymbol(string symbol)
    {
      return await _client.ExchangeMarketSymbolToGlobalMarketSymbolAsync(symbol);
    }

    public async Task Withdraw()
    {
      await _client.WithdrawAsync(new ExchangeWithdrawalRequest());
    }

    public ExchangeMarginPositionResult GetPositions(string symbol)
    {
      return _client.GetOpenPositionAsync(symbol).Result;
    }

    public async Task<List<CEOrder>> GetOpenOrdersAsync()
    {
      var openOrders = await _client.GetOpenOrderDetailsAsync();
      return openOrders
          .Select(t => new CEOrder()
          {
            Exchange = Exchange,
            ClientOrderId = t.ClientOrderId,
            OrderId = t.OrderId,
            Symbol = t.MarketSymbol,
            TimeStamp = t.CompletedDate ?? DateTime.UtcNow,
            Side = t.IsBuy
                  ? Models.Enums.CEOrderSide.BuyOpen
                  : Models.Enums.CEOrderSide.SellClose,
            Price = t.Price ?? 0m,
            FillPrice = t.AveragePrice ?? 0m,
            SizeFilled = t.AmountFilled ?? 0m,
            Size = t.Amount,
            Status = GetOrderStatus(t.Result),
            CompleteTimeStamp = t.CompletedDate,
          })
          .ToList();
    }

    public async Task<List<CEOrder>> GetOpenOrdersAsync(string symbol)
    {
      var openOrders = await _client.GetOpenOrderDetailsAsync(symbol);
      return openOrders
          .Select(t => new CEOrder()
          {
            Exchange = Exchange,
            ClientOrderId = t.ClientOrderId,
            OrderId = t.OrderId,
            Symbol = t.MarketSymbol,
            TimeStamp = t.CompletedDate ?? DateTime.UtcNow,
            Side = t.IsBuy
                  ? Models.Enums.CEOrderSide.BuyOpen
                  : Models.Enums.CEOrderSide.SellClose,
            Price = t.Price ?? 0m,
            FillPrice = t.AveragePrice ?? 0m,
            SizeFilled = t.AmountFilled ?? 0m,
            Size = t.Amount,
            Status = GetOrderStatus(t.Result),
            CompleteTimeStamp = t.CompletedDate,
          })
          .ToList();
    }

    private CEOrderStatus GetOrderStatus(ExchangeAPIOrderResult result)
    {
      switch (result)
      {
        case ExchangeAPIOrderResult.Open:
          return CEOrderStatus.Opening;
        case ExchangeAPIOrderResult.Filled:
          return CEOrderStatus.Filled;
        case ExchangeAPIOrderResult.Canceled:
          return CEOrderStatus.Cancelled;
        case ExchangeAPIOrderResult.FilledPartially:
          return CEOrderStatus.PartiallyFilled;
        case ExchangeAPIOrderResult.Rejected:
          return CEOrderStatus.Rejected;
        case ExchangeAPIOrderResult.Expired:
          return CEOrderStatus.Expired;
        default:
          return CEOrderStatus.Unknown;
      }
    }

    public async Task<IEnumerable<CECandlestick>> GetCandlestickDataAsync(
        string symbol,
        int periodSeconds,
        DateTime? startTime = null,
        DateTime? endTime = null,
        int? limit = null
    )
    {
      CECandlestickTimeFrame timeFrame = periodSeconds switch
      {
        60 => CECandlestickTimeFrame.OneMinute,
        300 => CECandlestickTimeFrame.FiveMinutes,
        900 => CECandlestickTimeFrame.FifteenMinutes,
        3600 => CECandlestickTimeFrame.OneHour,
        14400 => CECandlestickTimeFrame.FourHours,
        86400 => CECandlestickTimeFrame.OneDay,
        _ => CECandlestickTimeFrame.None,
      };
      return (
          await _client.GetCandlesAsync(symbol, periodSeconds, startTime, endTime, limit)
      ).Select(t => new CECandlestick()
      {
        Exchange = Exchange,
        Symbol = symbol,
        Open = t.OpenPrice,
        High = t.HighPrice,
        Low = t.LowPrice,
        Close = t.ClosePrice,
        StartTime = t.Timestamp,
        EndTime = t.Timestamp.AddSeconds(periodSeconds),
        BaseVolume = t.BaseCurrencyVolume,
        QuoteVolume = t.QuoteCurrencyVolume,
        Timeframe = timeFrame,
        ReceivedTimestamp = DateTime.UtcNow,
      });
    }

    public virtual async Task<(
        List<CEOrder> orders,
        List<CETrade> trades
    )> GetHistoricalOrdersAndTradesAsync(DateTime? afterDate = null)
    {
      var data = (await _client.GetCompletedOrderDetailsAsync(afterDate: afterDate)).ToList();
      return HistoricalOrdersAndTradesToTuple(data);
    }

    protected (List<CEOrder> orders, List<CETrade> trades) HistoricalOrdersAndTradesToTuple(
        List<ExchangeOrderResult> data
    )
    {
      List<CEOrder> orders = new List<CEOrder>();
      List<CETrade> trades = new List<CETrade>();
      foreach (var item in data)
      {
        orders.Add(
            new CEOrder()
            {
              Exchange = Exchange,
              OrderId = item.OrderId,
              ClientOrderId = item.ClientOrderId,
              FillPrice = item.AveragePrice ?? 0m,
              SizeFilled = item.AmountFilled ?? 0m,
              CompleteTimeStamp = item.CompletedDate,
              Symbol = item.MarketSymbol,
              TimeStamp = item.OrderDate,
              Status =
                    item.AmountFilled == item.Amount
                        ? CEOrderStatus.Filled
                        : CEOrderStatus.Cancelled, // or other status based on your logic
              Price = item.Price ?? 0m,
              Side = item.IsBuy ? CEOrderSide.BuyOpen : CEOrderSide.SellClose,
              Size = item.Amount,
            }
        );
        if (item.TradeId != null)
        {
          trades.Add(
              new CETrade()
              {
                Exchange = Exchange,
                Price = item.Price ?? 0m,
                Size = item.Amount,
                Timestamp = item.TradeDate ?? item.OrderDate,
                ReceivedTimestamp = DateTime.UtcNow,
                Side = item.IsBuy ? CETradeSide.Buy : CETradeSide.Sell,
                Symbol = item.MarketSymbol,
                OrderId = item.OrderId,
              }
          );
        }
      }
      return (orders, trades);
    }

    public async Task<Dictionary<string, decimal>> GetAvailableBalances()
    {
      return await _client.GetAmountsAsync();
    }

    public async Task<Dictionary<string, decimal>> GetAvailableTradingBalances()
    {
      return await _client.GetAmountsAvailableToTradeAsync();
    }

    public async Task<CEQuote> GetQuote(string symbol)
    {
      var data = await _client.GetTickerAsync(symbol);
      return new CEQuote()
      {
        Exchange = Exchange,
        Symbol = symbol,
        Ask = data.Ask,
        Bid = data.Bid,
        Last = data.Last,
      };
    }

    public async Task<decimal> GetAvailableBalance(string symbol)
    {
      return (await _client.GetAmountsAsync()).FirstOrDefault(t => t.Key == symbol).Value;
    }

    public string GetDepositAddress(string symbol)
    {
      return _client.GetDepositAddressAsync(symbol).Result.Address;
    }

    public async Task<CETopOfBook> GetTopOfBook(
        CEBookLevelSide side,
        string symbol,
        decimal levelSize = 0.005m,
        int maxLevels = 30
    )
    {
      var orderBook = await GetOrderBook(symbol, levelSize, maxLevels);
      return ProcessTopOfBook(orderBook, side);
    }

    public CETopOfBook ProcessTopOfBook(CEBook orderBook, CEBookLevelSide side)
    {
      if (side == CEBookLevelSide.Bid)
      {
        var bestBid = orderBook.Bids.MaxBy(t => t.Price);
        return new CETopOfBook()
        {
          Exchange = Exchange,
          Price = bestBid.Price,
          Side = side,
          Size = bestBid.Size,
          Symbol = orderBook.Symbol,
        };
      }
      else
      {
        var bestAsk = orderBook.Asks.MinBy(t => t.Price);
        return new CETopOfBook()
        {
          Exchange = Exchange,
          Price = bestAsk.Price,
          Side = side,
          Size = bestAsk.Size,
          Symbol = orderBook.Symbol,
        };
      }
    }

    public async Task<(CETopOfBook bid, CETopOfBook ask)> GetTopOfBook(
        string symbol,
        decimal levelSize = 0.005m,
        int maxLevels = 30
    )
    {
      var orderbook = await GetOrderBook(symbol, levelSize, maxLevels);
      var bestBid = orderbook.Bids.MaxBy(t => t.Price);
      var topoBid = new CETopOfBook()
      {
        Exchange = Exchange,
        Price = bestBid.Price,
        Side = CEBookLevelSide.Bid,
        Size = bestBid.Size,
        Symbol = symbol,
      };
      var bestAsk = orderbook.Asks.MinBy(t => t.Price);
      var topoAsk = new CETopOfBook()
      {
        Exchange = Exchange,
        Price = bestAsk.Price,
        Side = CEBookLevelSide.Ask,
        Size = bestAsk.Size,
        Symbol = symbol,
      };
      return (topoBid, topoAsk);
    }

    public async Task<List<CETrade>> GetTimeAndSales(string symbol, int? limit = 50)
    {
      var trades = await _client.GetRecentTradesAsync(symbol, limit);
      return trades.Select(t => ParseTrade(t, symbol)).ToList();
    }

    public CETrade ParseTrade(ExchangeTrade trade, string? symbolOverride = null)
    {
      return new CETrade()
      {
        Exchange = Exchange,
        Symbol = trade.Symbol ?? symbolOverride,
        Timestamp = trade.Timestamp,
        Price = trade.Price,
        Size = trade.Amount,
        Side = trade.IsBuy ? CETradeSide.Buy : CETradeSide.Sell,
      };
    }

    public static ICrossExchangeClient GetClient(string exchange, CEConfiguration configuration)
    {
      switch (exchange)
      {
        case "CryptoCom":
          return new CryptoComClient(
              configuration.Exchanges.Find(t => t.Name == CEExchangeType.CryptoCom)
          );
        case "BinanceUS":
          return new BinanceClient(
              configuration.Exchanges.Find(t => t.Name == CEExchangeType.BinanceUS)
          );
        case "Kraken":
          return new KrakenClient(
              configuration.Exchanges.Find(t => t.Name == CEExchangeType.Kraken)
          );
        case "Gemini":
          return new GeminiClient(
              configuration.Exchanges.Find(t => t.Name == CEExchangeType.Gemini)
          );
        default:
          throw new NotImplementedException();
      }
    }

    // Dispose the HttpClient when done
    public void Dispose()
    {
      _client.Dispose();
    }
  }
}
