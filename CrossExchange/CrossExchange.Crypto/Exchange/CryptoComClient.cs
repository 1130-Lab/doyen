using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using CryptoCom.Net.Clients;
using CryptoCom.Net.Enums;
using ExchangeSharp;
using Serilog;

namespace CrossExchange.Crypto.Exchange
{
  public class CryptoComClient : ICrossExchangeClient
  {
    public CEExchangeType Exchange => CEExchangeType.CryptoCom;

    private CryptoComRestClient? _client;

    public CEExchange Configuration { get; set; }

    public bool OrderIdIsClientOrderId => false;

    private int _clientOrderIncrementor;

    private readonly string _clientGuid = Guid.NewGuid().ToString("N").ToUpperInvariant();

    private string _clientOrderId =>
        _clientGuid + Interlocked.Increment(ref _clientOrderIncrementor);

    public CryptoComClient()
    {
      Configuration = GetDefaultConfiguration();
    }

    public CryptoComClient(CEExchange configuration)
    {
      Configuration = GetDefaultConfiguration();
      Configuration.Merge(configuration);
    }

    private static CEExchange GetDefaultConfiguration()
    {
      return new CEExchange()
      {
        Name = CEExchangeType.CryptoCom,
        PairFormat = "{base}_{quote}",
      };
    }

    public Task<bool> Initialize()
    {
      try
      {
        _client = new CryptoComRestClient(opts =>
        {
          opts.AutoTimestamp = false;
          if (
                      !string.IsNullOrEmpty(Configuration.PublicAPIKey)
                      && !string.IsNullOrEmpty(Configuration.PrivateAPIKey)
                  )
          {
            opts.ApiCredentials = new CryptoExchange.Net.Authentication.ApiCredentials(
                        Configuration.PublicAPIKey,
                        Configuration.PrivateAPIKey
                    );
          }
        });
        return Task.FromResult(true);
      }
      catch (Exception ex)
      {
        Log.Logger.Error("Exception initializing CryptCom client: {ex}", ex);
        return Task.FromResult(true);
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
      CECandlestickTimeFrame timeframe = CEWebSocketPublic.GetTimeframe(periodSeconds);
      var klines = (
          await _client.ExchangeApi.ExchangeData.GetKlinesAsync(
              symbol,
              GetKlineInterval(periodSeconds),
              startTime,
              endTime,
              limit
          )
      ).Data;
      var candles = klines.Select(t => new CECandlestick()
      {
        Exchange = Exchange,
        Symbol = symbol,
        Open = t.OpenPrice,
        High = t.HighPrice,
        Low = t.LowPrice,
        Close = t.ClosePrice,
        StartTime = t.OpenTime,
        EndTime = t.OpenTime.AddSeconds(periodSeconds),
        BaseVolume = t.Volume,
        Timeframe = timeframe,
        QuoteVolume = 0m,
        ReceivedTimestamp = DateTime.UtcNow,
      });
      return candles;
    }

    private KlineInterval GetKlineInterval(int periodSeconds)
    {
      return periodSeconds switch
      {
        60 => KlineInterval.OneMinute,
        300 => KlineInterval.FiveMinutes,
        900 => KlineInterval.FifteenMinutes,
        3600 => KlineInterval.OneHour,
        14400 => KlineInterval.FourHours,
        86400 => KlineInterval.OneDay,
        _ => throw new ArgumentException($"Unsupported period: {periodSeconds} seconds"),
      };
    }

    public async Task<Dictionary<string, CEQuote>> GetSymbolsAsync()
    {
      var content = await _client.ExchangeApi.ExchangeData.GetTickersAsync();
      var quotes = content
          .Data.GroupBy(t => t.Symbol)
          .Select(t => new CEQuote()
          {
            Exchange = Exchange,
            Symbol = t.Key,
            Ask = t.Average(t => t.BestAskPrice) ?? 0m,
            Bid = t.Average(t => t.BestBidPrice) ?? 0m,
            Last = t.Average(t => t.LastPrice) ?? 0m,
          });
      return quotes.ToDictionary(k => k.Symbol);
    }

    public async Task<Dictionary<string, decimal>> GetAvailableBalances()
    {
      Dictionary<string, decimal> balances = new Dictionary<string, decimal>();
      var cryptoComBalances = await _client.ExchangeApi.Account.GetBalancesAsync();
      foreach (var balance in cryptoComBalances.Data)
      {
        balances.Add(balance.AssetName, balance.TotalAvailableBalance);
      }
      return balances;
    }

    public Task<string> GetExchangeSymbolFromGlobalSymbol(string symbol)
    {
      return Task.FromResult(symbol.Replace("-", "_").ToUpperInvariant());
    }

    public Task<string> GetGlobalSymbolFromExchangeSymbol(string symbol)
    {
      return Task.FromResult(symbol.Replace("_", "-").ToUpperInvariant());
    }

    public string GetNormalizedSymbol(string symbol)
    {
      // Global symbol format is BASE-QUOTE, e.g., BTC-USDT
      if (symbol.Contains('-'))
      {
        symbol = symbol.Replace('-', '_');
      }
      return symbol.ToUpperInvariant();
    }

    public async Task<List<CETrade>> GetTimeAndSales(string symbol, int? limit = 50)
    {
      var data = await _client.ExchangeApi.ExchangeData.GetTradeHistoryAsync(
          symbol,
          limit: limit
      );
      return data
          .Data.Select(t => new CETrade()
          {
            Exchange = Exchange,
            Price = t.Price,
            Size = t.Quantity,
            OrderId = t.TradeId,
            Timestamp = t.Timestamp,
            ReceivedTimestamp = DateTime.UtcNow,
            Side = t.Side == OrderSide.Buy ? CETradeSide.Buy : CETradeSide.Sell,
            Symbol = t.Symbol,
          })
          .ToList();
    }

    public async Task<List<CEOrder>> GetOpenOrdersAsync()
    {
      var openOrders = await _client.ExchangeApi.Trading.GetOpenOrdersAsync();
      return openOrders
          .Data.Select(t => new CEOrder()
          {
            Exchange = Exchange,
            ClientOrderId = t.ClientOrderId,
            Symbol = t.Symbol,
            OrderId = t.OrderId,
            Side =
                  t.OrderSide == CryptoCom.Net.Enums.OrderSide.Buy
                      ? CEOrderSide.BuyOpen
                      : CEOrderSide.SellClose,
            Price = t.Price,
            Size = t.Quantity,
            Status = GetOrderStatus(t.Status),
            TimeStamp = t.OrderDate,
            FillPrice = t.AveragePrice ?? 0m,
            SizeFilled = t.QuantityFilled,
          })
          .ToList();
    }

    public async Task<List<CEOrder>> GetOpenOrdersAsync(string symbol)
    {
      var openOrders = await _client.ExchangeApi.Trading.GetOpenOrdersAsync(symbol);
      return openOrders
          .Data.Select(t => new CEOrder()
          {
            Exchange = Exchange,
            ClientOrderId = t.ClientOrderId,
            Symbol = t.Symbol,
            OrderId = t.OrderId,
            Side =
                  t.OrderSide == CryptoCom.Net.Enums.OrderSide.Buy
                      ? CEOrderSide.BuyOpen
                      : CEOrderSide.SellClose,
            Price = t.Price,
            Size = t.Quantity,
            Status = GetOrderStatus(t.Status),
            TimeStamp = t.OrderDate,
            FillPrice = t.AveragePrice ?? 0m,
            SizeFilled = t.QuantityFilled,
          })
          .ToList();
    }

    private CEOrderStatus GetOrderStatus(CryptoCom.Net.Enums.OrderStatus status)
    {
      return status switch
      {
        CryptoCom.Net.Enums.OrderStatus.New => CEOrderStatus.Opening,
        CryptoCom.Net.Enums.OrderStatus.Active => CEOrderStatus.Open,
        CryptoCom.Net.Enums.OrderStatus.Filled => CEOrderStatus.Filled,
        CryptoCom.Net.Enums.OrderStatus.Canceled => CEOrderStatus.Cancelled,
        CryptoCom.Net.Enums.OrderStatus.Expired => CEOrderStatus.Expired,
        CryptoCom.Net.Enums.OrderStatus.Rejected => CEOrderStatus.Rejected,
        _ => CEOrderStatus.Unknown,
      };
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
      var response = await _client.ExchangeApi.Trading.PlaceOrderAsync(
          symbol,
          side == CEOrderSide.BuyOpen
              ? CryptoCom.Net.Enums.OrderSide.Buy
              : CryptoCom.Net.Enums.OrderSide.Sell,
          GetOrderType(orderType),
          amount,
          amount,
          price,
          _clientOrderId,
          postOnly: postOnly
      );

      var result = response.Data;
      if (OrderIdIsClientOrderId)
      {
        result.ClientOid = result.OrderId;
      }
      return new CEOrder()
      {
        Exchange = Exchange,
        OrderId = result.OrderId,
        ClientOrderId = result.ClientOid,
        Symbol = symbol,
        TimeStamp = DateTime.UtcNow,
        Status = CEOrderStatus.Opening,
        Price = price,
        Side = side,
        Size = amount,
      };
    }

    private static CryptoCom.Net.Enums.OrderType GetOrderType(CEOrderType orderType)
    {
      return orderType switch
      {
        CEOrderType.Limit => CryptoCom.Net.Enums.OrderType.Limit,
        CEOrderType.Market => CryptoCom.Net.Enums.OrderType.Market,
        CEOrderType.Stop => CryptoCom.Net.Enums.OrderType.StopLoss,
        _ => throw new ArgumentException("Invalid order type"),
      };
    }

    public async Task CancelOrder(string orderId, string marketSymbol)
    {
      await _client.ExchangeApi.Trading.CancelOrderAsync(orderId);
    }

    public async Task<bool> CancelOrder(string orderId)
    {
      var result = await _client.ExchangeApi.Trading.CancelOrderAsync(orderId);
      return result.Success;
    }

    public async Task CancelAllOrders()
    {
      var data = await GetOpenOrdersAsync();
      foreach (var order in data)
      {
        if (order != null && order.OrderId != null)
        {
          await CancelOrder(order.OrderId);
        }
      }
    }

    public async Task<(
        List<CEOrder> orders,
        List<CETrade> trades
    )> GetHistoricalOrdersAndTradesAsync(DateTime? afterDate = null)
    {
      List<CEOrder> orders = await GetOpenOrdersAsync();
      List<CETrade> trades = [];
      var data = await _client.ExchangeApi.Trading.GetUserTradesAsync(startTime: afterDate);
      foreach (var item in data.Data)
      {
        if (item.TradeId != null)
        {
          trades.Add(
              new CETrade()
              {
                Exchange = Exchange,
                Price = item.Price,
                Size = item.Quantity,
                Timestamp = item.TransactTime,
                ReceivedTimestamp = DateTime.UtcNow,
                Side =
                      item.OrderSide == CryptoCom.Net.Enums.OrderSide.Buy
                          ? CETradeSide.Buy
                          : CETradeSide.Sell,
                Symbol = item.Symbol,
                OrderId = item.OrderId,
              }
          );
        }
      }
      return (orders, trades);
    }

    // Missing interface methods that need implementation
    public Task<CEQuote> GetQuote(string symbol)
    {
      throw new NotImplementedException();
    }

    public Task<CEBook> GetOrderBook(string symbol, decimal levelSize, int maxLevels = 100)
    {
      throw new NotImplementedException();
    }

    public Task<CETopOfBook> GetTopOfBook(
        CEBookLevelSide side,
        string symbol,
        decimal levelSize = 0.005m,
        int maxLevels = 100
    )
    {
      throw new NotImplementedException();
    }

    public Task<Dictionary<string, decimal>> GetFeesAsync()
    {
      throw new NotImplementedException();
    }

    public Task<decimal> GetAvailableBalance(string symbol)
    {
      throw new NotImplementedException();
    }

    public Task<Dictionary<string, decimal>> GetAvailableTradingBalances()
    {
      throw new NotImplementedException();
    }

    public Task CancelOrders()
    {
      throw new NotImplementedException();
    }

    public Task<IWebSocket> GetOrdersWebSocketAsync(Action<ExchangeOrderResult> callback)
    {
      throw new NotImplementedException();
    }

    public Task<IWebSocket> GetTradesWebSocketAsync(
        string symbol,
        Func<KeyValuePair<string, ExchangeTrade>, Task> callback
    )
    {
      throw new NotImplementedException();
    }

    public Task<IWebSocket> GetOrderBookWebSocketAsync(
        string symbol,
        Action<ExchangeOrderBook> callback
    )
    {
      throw new NotImplementedException();
    }

    public CEBook ProcessOrderBookByAssetSize(ExchangeOrderBook data, decimal levelSize)
    {
      throw new NotImplementedException();
    }

    public CETopOfBook ProcessTopOfBook(CEBook orderBook, CEBookLevelSide side)
    {
      throw new NotImplementedException();
    }

    public ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
    {
      return new CryptoComAuthenticatedWebSocket(Configuration);
    }

    public ICEPublicWebSocket GetPublicWebsocket()
    {
      return new CryptoComPublicWebSocket(Configuration);
    }
  }
}
