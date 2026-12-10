using System.ComponentModel;
using System.Text.Json.Serialization;
using CrossExchange.Models.Enums;

namespace CrossExchange.Models
{
    public enum CECandlestickTimeFrame
    {
        None,
        OneMinute,
        FiveMinutes,
        FifteenMinutes,
        OneHour,
        FourHours,
        OneDay,
    };

    public class CECandlestick
    {
        public string? Symbol { get; set; }
        public CEExchangeType Exchange { get; set; }
        public CECandlestickTimeFrame Timeframe { get; set; }
        public DateTimeOffset ReceivedTimestamp { get; set; }
        public DateTimeOffset StartTime { get; set; }
        public DateTimeOffset EndTime { get; set; }
        public decimal Open { get; set; }
        public decimal High { get; set; }
        public decimal Low { get; set; }
        public decimal Close { get; set; }
        public decimal BaseVolume { get; set; }
        public decimal QuoteVolume { get; set; }

        /// <summary>
        /// This is used for Artificial Candles
        /// </summary>
        [JsonIgnore]
        [Browsable(false)]
        public decimal PrecandleVolume { get; set; }

        /// <summary>
        /// Reuses data for a new candle.
        /// </summary>
        public void Reuse(
            DateTimeOffset startTime,
            DateTimeOffset endTime,
            decimal close,
            decimal volume
        )
        {
            StartTime = startTime;
            EndTime = endTime;
            Open = close;
            High = close;
            Low = close;
            Close = close;
            BaseVolume = 0m;
            QuoteVolume = 0m;
            PrecandleVolume = volume;
            ReceivedTimestamp = DateTime.UtcNow;
        }

        public CECandlestick Clone()
        {
            return new CECandlestick
            {
                Symbol = this.Symbol,
                Exchange = this.Exchange,
                Timeframe = this.Timeframe,
                ReceivedTimestamp = this.ReceivedTimestamp,
                StartTime = this.StartTime,
                EndTime = this.EndTime,
                Open = this.Open,
                High = this.High,
                Low = this.Low,
                Close = this.Close,
                BaseVolume = this.BaseVolume,
                QuoteVolume = this.QuoteVolume,
            };
        }
    }
}
