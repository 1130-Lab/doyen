using System.Collections.Concurrent;
using CrossExchange.Models;
using CrossExchange.Models.Interfaces;

namespace CrossExchange.Websockets
{
  public class CEWebSocketPublic : CEWebSocket, ICEPublicWebSocket
  {
    public bool ProcessDataEvents { get; set; } = true;
    public Action<CECandlestick>? CandlestickUpdate { get; set; }
    public Action<CEBook>? OrderBookUpdate { get; set; }
    public Action<CETrade>? TradeUpdate { get; set; }
    public Dictionary<string, CEBook> Books { get; set; }
    public int Depth { get; set; }
    public bool IsSnapshotOnly { get; set; }

    public readonly ConcurrentDictionary<string, SemaphoreSlim> BookLocks = [];

    public readonly Dictionary<string, Dictionary<decimal, decimal>> Bids = [];

    public readonly Dictionary<string, Dictionary<decimal, decimal>> Asks = [];

    public CEWebSocketPublic(CEExchange config, string url)
    {
      CEConfiguration.Merge(config);
      WsUrl = url;
      Books = [];
    }

    public void AcquireOrderBookLock(string name)
    {
      if (BookLocks.TryGetValue(name, out SemaphoreSlim? bookLock) && bookLock != null)
      {
        bookLock.Wait();
      }
      else
      {
        throw new InvalidOperationException(
            $"Order book lock for {name} does not exist. Please create it before acquiring."
        );
      }
    }

    public void ReleaseOrderBookLock(string name)
    {
      if (BookLocks.TryGetValue(name, out SemaphoreSlim? bookLock) && bookLock != null)
      {
        bookLock.Release();
      }
      else
      {
        throw new InvalidOperationException(
            $"Order book lock for {name} does not exist. Please create it before releasing."
        );
      }
    }

    public CEBook GetCombinedBook(
        string symbol,
        Dictionary<decimal, decimal> bids,
        Dictionary<decimal, decimal> asks,
        ref bool hasUpdate
    )
    {
      if (BookLocks.TryGetValue(symbol, out SemaphoreSlim? bookLock) && bookLock != null)
      {
        if (bookLock.CurrentCount > 0)
          throw new InvalidOperationException("Order book lock is not acquired");
        if (!Books.TryGetValue(symbol, out CEBook? book))
        {
          book = new CEBook(CEConfiguration.Name)
          {
            Symbol = symbol,
            Exchange = CEConfiguration.Name,
            Subscribed = true,
            Depth = Depth,
            IsSnapshotOnly = IsSnapshotOnly,
          };
          Books.Add(symbol, book);
        }
        foreach (var bid in bids)
        {
          hasUpdate |= book.AddOrUpdateBid(
              CEConfiguration.Name,
              symbol,
              bid.Key,
              bid.Value
          );
        }
        foreach (var ask in asks)
        {
          hasUpdate |= book.AddOrUpdateAsk(
              CEConfiguration.Name,
              symbol,
              ask.Key,
              ask.Value
          );
        }
        book.LastUpdate = DateTime.UtcNow;
        book.TruncateBook();
        return book;
      }
      else
      {
        throw new InvalidOperationException(
            $"Order book lock for {symbol} does not exist. Please create it before acquiring."
        );
      }
    }

    public bool TryClearBook(string symbol)
    {
      AcquireOrderBookLock(symbol);
      try
      {
        if (Books.TryGetValue(symbol, out CEBook? book))
        {
          book.Clear();
          return true;
        }
        return false;
      }
      finally
      {
        ReleaseOrderBookLock(symbol);
      }
    }

    public virtual Task<WebsocketRequestResult> SubscribeHeartbeatsAsync()
    {
      throw new NotImplementedException();
    }

    public virtual Task<WebsocketRequestResult> SubscribeOrderBookAsync(string pair)
    {
      throw new NotImplementedException();
    }

    public virtual Task<WebsocketRequestResult> SubscribeTradesAsync(string pair)
    {
      throw new NotImplementedException();
    }

    public virtual Task<WebsocketRequestResult> SubscribeCandlesticksAsync(
        string pair,
        int periodSeconds
    )
    {
      throw new NotImplementedException();
    }

    public virtual Task<WebsocketRequestResult> UnsubscribeCandlesticksAsync(
        string pair,
        int periodSeconds
    )
    {
      throw new NotImplementedException();
    }

    public virtual Task<WebsocketRequestResult> SubscribeLevel2Async(string pair)
    {
      throw new NotImplementedException();
    }

    public virtual Task<WebsocketRequestResult> UnsubscribeOrderBookAsync(string pair)
    {
      throw new NotImplementedException();
    }

    public virtual Task<WebsocketRequestResult> UnsubscribeTradesAsync(string pair)
    {
      throw new NotImplementedException();
    }

    public virtual Task<WebsocketRequestResult> UnsubscribeLevel2Async(string pair)
    {
      throw new NotImplementedException();
    }

    public static int GetTimeframe(CECandlestickTimeFrame timeframe)
    {
      return timeframe switch
      {
        CECandlestickTimeFrame.OneMinute => 60,
        CECandlestickTimeFrame.FiveMinutes => 60 * 5,
        CECandlestickTimeFrame.FifteenMinutes => 60 * 15,
        CECandlestickTimeFrame.OneHour => 60 * 60,
        CECandlestickTimeFrame.FourHours => 60 * 60 * 4,
        CECandlestickTimeFrame.OneDay => 60 * 60 * 24,
        _ => throw new ArgumentOutOfRangeException(nameof(timeframe), timeframe, null),
      };
    }

    public static CECandlestickTimeFrame GetTimeframe(int periodSeconds)
    {
      if (periodSeconds <= 60)
      {
        return CECandlestickTimeFrame.OneMinute;
      }
      else if (periodSeconds <= 60 * 5)
      {
        return CECandlestickTimeFrame.FiveMinutes;
      }
      else if (periodSeconds <= 60 * 15)
      {
        return CECandlestickTimeFrame.FifteenMinutes;
      }
      else if (periodSeconds <= 60 * 60)
      {
        return CECandlestickTimeFrame.OneHour;
      }
      else if (periodSeconds <= 60 * 60 * 4)
      {
        return CECandlestickTimeFrame.FourHours;
      }
      else
      {
        return CECandlestickTimeFrame.OneDay;
      }
    }
  }
}
