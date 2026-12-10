using System;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Doyen.Protos.V1;
using Doyen.SimClient;

namespace CrossExchange.Doyen.Services.DoyenSim
{
    /// <summary>Converts Doyen sim protocol messages into the CrossExchange models the UI consumes.</summary>
    internal static class SimMapping
    {
        internal const CEExchangeType Exchange = CEExchangeType.Simulated;
        internal const string MarginAsset = "USDT";

        internal static CEOrder ToCE(Order o) => new()
        {
            Exchange = Exchange,
            OrderId = o.OrderId,
            // The UI keys orders by OrderId from streams and ClientOrderId from REST; keep them identical.
            ClientOrderId = o.OrderId,
            Symbol = o.Symbol,
            Price = Wire.ToDecimal(o.Price),
            Size = Wire.ToDecimal(o.Qty),
            SizeFilled = Wire.ToDecimal(o.FilledQty),
            FillPrice = Wire.ToDecimal(o.AvgFillPrice),
            Side = o.Side == Side.Buy ? CEOrderSide.BuyOpen : CEOrderSide.SellClose,
            Type = o.Type switch
            {
                OrderType.Market => CEOrderType.Market,
                OrderType.StopMarket or OrderType.TakeProfitMarket => CEOrderType.StopMarket,
                OrderType.StopLimit or OrderType.TakeProfitLimit => CEOrderType.StopLimit,
                _ => CEOrderType.Limit,
            },
            Status = o.Status switch
            {
                OrderStatus.PendingNew => CEOrderStatus.Opening,
                OrderStatus.New => CEOrderStatus.Open,
                OrderStatus.PartiallyFilled => CEOrderStatus.PartiallyFilled,
                OrderStatus.Filled => CEOrderStatus.Filled,
                OrderStatus.PendingCancel => CEOrderStatus.Cancelling,
                OrderStatus.Canceled => CEOrderStatus.Cancelled,
                OrderStatus.Rejected => CEOrderStatus.Rejected,
                OrderStatus.Expired => CEOrderStatus.Expired,
                _ => CEOrderStatus.Unknown,
            },
            TimeStamp = Wire.ToDateTime(o.CreatedNs).UtcDateTime,
            CompleteTimeStamp = o.Status is OrderStatus.Filled or OrderStatus.Canceled or OrderStatus.Rejected or OrderStatus.Expired
                ? Wire.ToDateTime(o.UpdatedNs).UtcDateTime
                : null,
        };

        internal static CETrade ToCE(Fill f) => new()
        {
            Exchange = Exchange,
            Symbol = f.Symbol,
            OrderId = f.OrderId,
            Price = Wire.ToDecimal(f.Price),
            Size = Wire.ToDecimal(f.Qty),
            Side = f.Side == Side.Buy ? CETradeSide.Buy : CETradeSide.Sell,
            Timestamp = Wire.ToDateTime(f.TsNs),
            ReceivedTimestamp = DateTimeOffset.UtcNow,
        };

        internal static CETrade ToCE(Trade t) => new()
        {
            Exchange = Exchange,
            Symbol = t.Symbol,
            Price = Wire.ToDecimal(t.Price),
            Size = Wire.ToDecimal(t.Qty),
            Side = t.AggressorSide == Side.Buy ? CETradeSide.Buy : CETradeSide.Sell,
            Timestamp = Wire.ToDateTime(t.TsNs),
            ReceivedTimestamp = DateTimeOffset.UtcNow,
        };

        internal static CEBook ToCE(OrderBook b)
        {
            var book = new CEBook(Exchange)
            {
                Symbol = b.Symbol,
                LastUpdate = Wire.ToDateTime(b.TsNs).UtcDateTime,
                IsSnapshotOnly = true,
                Depth = Math.Max(b.Bids.Count, b.Asks.Count),
            };
            foreach (var l in b.Bids) book.AddOrUpdateBid(Exchange, b.Symbol, Wire.ToDecimal(l.Price), Wire.ToDecimal(l.Qty));
            foreach (var l in b.Asks) book.AddOrUpdateAsk(Exchange, b.Symbol, Wire.ToDecimal(l.Price), Wire.ToDecimal(l.Qty));
            book.TruncateBook(); // Sorts levels and sets BestBid/BestAsk.
            return book;
        }

        internal static CECandlestick ToCE(Candle c)
        {
            var start = Wire.ToDateTime(c.OpenTimeNs);
            return new CECandlestick
            {
                Exchange = Exchange,
                Symbol = c.Symbol,
                Timeframe = ToTimeframe(c.Interval),
                StartTime = start,
                EndTime = start.AddSeconds(ToSeconds(c.Interval)),
                ReceivedTimestamp = DateTimeOffset.UtcNow,
                Open = Wire.ToDecimal(c.Open),
                High = Wire.ToDecimal(c.High),
                Low = Wire.ToDecimal(c.Low),
                Close = Wire.ToDecimal(c.Close),
                BaseVolume = Wire.ToDecimal(c.Volume),
            };
        }

        internal static CEAccountBalance ToCE(AccountState a)
        {
            var available = Wire.ToDecimal(a.AvailableBalance);
            return new CEAccountBalance
            {
                Exchange = Exchange,
                Timestamp = DateTime.UtcNow,
                Balances = new()
                {
                    // Locked = margin in use plus unrealized PnL, so Total equals equity.
                    [MarginAsset] = new CEAssetBalance { Available = available, Locked = Wire.ToDecimal(a.Equity) - available },
                },
            };
        }

        internal static Interval ToInterval(int periodSeconds) => periodSeconds switch
        {
            <= 60 => Interval.Minute1,
            <= 300 => Interval.Minute5,
            <= 900 => Interval.Minute15,
            <= 3600 => Interval.Hour1,
            <= 14400 => Interval.Hour4,
            _ => Interval.Day1,
        };

        internal static int ToSeconds(Interval i) => i switch
        {
            Interval.Minute1 => 60,
            Interval.Minute5 => 300,
            Interval.Minute15 => 900,
            Interval.Hour1 => 3600,
            Interval.Hour4 => 14400,
            Interval.Day1 => 86400,
            _ => 60,
        };

        private static CECandlestickTimeFrame ToTimeframe(Interval i) => i switch
        {
            Interval.Minute1 => CECandlestickTimeFrame.OneMinute,
            Interval.Minute5 => CECandlestickTimeFrame.FiveMinutes,
            Interval.Minute15 => CECandlestickTimeFrame.FifteenMinutes,
            Interval.Hour1 => CECandlestickTimeFrame.OneHour,
            Interval.Hour4 => CECandlestickTimeFrame.FourHours,
            Interval.Day1 => CECandlestickTimeFrame.OneDay,
            _ => CECandlestickTimeFrame.None,
        };
    }
}
