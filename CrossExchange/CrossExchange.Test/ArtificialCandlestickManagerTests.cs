using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;

namespace CrossExchange.Test
{
    [TestClass]
    public class ArtificialCandlestickManagerTests
    {
        [TestMethod]
        public void CreateCandlesFromTimeSeries_CreatesExpectedCandles()
        {
            // Arrange
            var manager = new ArtificialCandlestickManager(
                baseFrequency: 60,
                timeframe: CECandlestickTimeFrame.OneMinute,
                exchange: CEExchangeType.BinanceUS,
                symbol: "BTCUSD"
            );

            var now = DateTimeOffset.UtcNow;
            var values = new Dictionary<DateTimeOffset, decimal>
            {
                { now, 100 },
                { now.AddSeconds(10), 105 },
                { now.AddSeconds(20), 102 },
                { now.AddSeconds(70), 110 }, // new candle
                { now.AddSeconds(80), 108 },
            };

            // Act
            var candles = manager.CreateCandlesFromTimeSeries(values);

            // Assert
            Assert.AreEqual(2, candles.Count);

            // First candle
            Assert.AreEqual(100, candles[0].Open);
            Assert.AreEqual(105, candles[0].High);
            Assert.AreEqual(100, candles[0].Low);
            Assert.AreEqual(102, candles[0].Close);

            // Second candle
            Assert.AreEqual(102, candles[1].Open);
            Assert.AreEqual(110, candles[1].High);
            Assert.AreEqual(108, candles[1].Close);
        }

        [TestMethod]
        public void CandleUpdate_CreatesNewCandle_WhenCurrentCandleIsNull()
        {
            // Arrange
            var manager = new ArtificialCandlestickManager(
                baseFrequency: 60,
                timeframe: CECandlestickTimeFrame.OneMinute,
                exchange: CEExchangeType.BinanceUS,
                symbol: "BTCUSD"
            );
            var updateTime = new DateTime(2024, 6, 1, 12, 0, 5, DateTimeKind.Utc);
            decimal close = 100m;

            // Act
            manager.CandleUpdate(updateTime, close, 10m);

            // Assert
            var candles = manager.Candlesticks;
            Assert.AreEqual(1, candles.Count);
            Assert.AreEqual(close, candles[0].Open);
            Assert.AreEqual(close, candles[0].Close);
            Assert.AreEqual(close, candles[0].High);
            Assert.AreEqual(close, candles[0].Low);
            Assert.AreEqual(updateTime, candles[0].ReceivedTimestamp);
            Assert.AreEqual("BTCUSD", candles[0].Symbol);
        }

        [TestMethod]
        public void CandleUpdate_UpdatesHighLowClose()
        {
            // Arrange
            var manager = new ArtificialCandlestickManager(
                baseFrequency: 60,
                timeframe: CECandlestickTimeFrame.OneMinute,
                exchange: CEExchangeType.BinanceUS,
                symbol: "BTCUSD"
            );
            var updateTime = new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc);
            manager.CandleUpdate(updateTime, 100m, 10m);
            manager.CandleUpdate(updateTime.AddSeconds(10), 110m, 10m);
            manager.CandleUpdate(updateTime.AddSeconds(20), 90m, 10m);
            manager.CandleUpdate(updateTime.AddSeconds(30), 105m, 10m);

            // Assert
            var candles = manager.Candlesticks;
            Assert.AreEqual(1, candles.Count);
            Assert.AreEqual(100m, candles[0].Open);
            Assert.AreEqual(105m, candles[0].Close);
            Assert.AreEqual(110m, candles[0].High);
            Assert.AreEqual(90m, candles[0].Low);
        }

        [TestMethod]
        public void CandleUpdate_VolumeSummation()
        {
            // Arrange
            var manager = new ArtificialCandlestickManager(
                baseFrequency: 300,
                timeframe: CECandlestickTimeFrame.FifteenMinutes,
                exchange: CEExchangeType.BinanceUS,
                symbol: "BTCUSD"
            );
            var updateTime = new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc);
            manager.CandleUpdate(updateTime, 100m, 1m);
            manager.CandleUpdate(updateTime.AddSeconds(240), 110m, 2m);
            manager.CandleUpdate(updateTime.AddSeconds(290), 110m, 3m);
            manager.CandleUpdate(updateTime.AddSeconds(400), 110m, 1m);
            manager.CandleUpdate(updateTime.AddSeconds(500), 110m, 2m);
            manager.CandleUpdate(updateTime.AddSeconds(559), 110m, 3m);
            manager.CandleUpdate(updateTime.AddSeconds(800), 110m, 1m);

            // Assert
            var candles = manager.Candlesticks;
            Assert.AreEqual(1, candles.Count);
            Assert.AreEqual(7m, candles[0].BaseVolume);
        }

        [TestMethod]
        public void CandleUpdate_StartsNewCandle_WhenEndTimeReached()
        {
            // Arrange
            var manager = new ArtificialCandlestickManager(
                baseFrequency: 60,
                timeframe: CECandlestickTimeFrame.OneMinute,
                exchange: CEExchangeType.BinanceUS,
                symbol: "BTCUSD"
            );
            var updateTime = new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc);
            manager.CandleUpdate(updateTime, 100m, 10m);
            // Move to next candle
            manager.CandleUpdate(updateTime.AddSeconds(60), 120m, 10m);

            // Assert
            var candles = manager.Candlesticks;
            Assert.AreEqual(2, candles.Count);
            Assert.AreEqual(100m, candles[0].Open);
            Assert.AreEqual(100m, candles[0].Close);
            Assert.AreEqual(candles[0].Close, candles[1].Open);
            Assert.AreEqual(120m, candles[1].Close);
        }

        [TestMethod]
        public void CandleUpdate_DoesNotChangeOpen_WhenUpdatingExistingCandle()
        {
            // Arrange
            var manager = new ArtificialCandlestickManager(
                baseFrequency: 60,
                timeframe: CECandlestickTimeFrame.OneMinute,
                exchange: CEExchangeType.BinanceUS,
                symbol: "BTCUSD"
            );
            var updateTime = new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc);
            manager.CandleUpdate(updateTime, 100m, 10m);
            manager.CandleUpdate(updateTime.AddSeconds(10), 110m, 10m);

            // Assert
            var candles = manager.Candlesticks;
            Assert.AreEqual(1, candles.Count);
            Assert.AreEqual(100m, candles[0].Open);
        }

        [TestMethod]
        public void CandleUpdate_MultipleCandles_AllDataCorrect()
        {
            // Arrange
            var manager = new ArtificialCandlestickManager(
                baseFrequency: 30,
                timeframe: CECandlestickTimeFrame.OneMinute,
                exchange: CEExchangeType.BinanceUS,
                symbol: "BTCUSD"
            );
            var baseTime = new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc);
            // Each minute is a new candle, 3 updates per candle
            var updates = new List<(DateTime, decimal)>
            {
                // Candle 1: 12:00:00 - 12:00:59
                (baseTime.AddSeconds(0), 100m),
                (baseTime.AddSeconds(10), 105m),
                (baseTime.AddSeconds(50), 102m),
                // Candle 2: 12:01:00 - 12:01:59
                (baseTime.AddSeconds(60), 110m),
                (baseTime.AddSeconds(70), 108m),
                (baseTime.AddSeconds(119), 115m),
                // Candle 3: 12:02:00 - 12:02:59
                (baseTime.AddSeconds(120), 120m),
                (baseTime.AddSeconds(130), 118m),
                (baseTime.AddSeconds(179), 125m),
                // Candle 4: 12:03:00 - 12:03:59
                (baseTime.AddSeconds(180), 130m),
                (baseTime.AddSeconds(190), 128m),
                (baseTime.AddSeconds(239), 135m),
            };

            // Act
            foreach (var (dt, price) in updates)
            {
                manager.CandleUpdate(dt, price, 10m);
            }

            // Assert
            var candles = manager.Candlesticks;
            Assert.AreEqual(4, candles.Count);

            // Candle 1
            Assert.AreEqual(100m, candles[0].Open);
            Assert.AreEqual(105m, candles[0].High);
            Assert.AreEqual(100m, candles[0].Low);
            Assert.AreEqual(102m, candles[0].Close);
            Assert.AreEqual(baseTime.AddSeconds(0), candles[0].StartTime);
            Assert.AreEqual(baseTime.AddSeconds(60), candles[0].EndTime);

            // Candle 2
            Assert.AreEqual(candles[0].Close, candles[1].Open);
            Assert.AreEqual(115m, candles[1].High);
            Assert.AreEqual(102m, candles[1].Low);
            Assert.AreEqual(115m, candles[1].Close);
            Assert.AreEqual(baseTime.AddSeconds(60), candles[1].StartTime);
            Assert.AreEqual(baseTime.AddSeconds(120), candles[1].EndTime);

            // Candle 3
            Assert.AreEqual(candles[1].Close, candles[2].Open);
            Assert.AreEqual(125m, candles[2].High);
            Assert.AreEqual(115m, candles[2].Low);
            Assert.AreEqual(125m, candles[2].Close);
            Assert.AreEqual(baseTime.AddSeconds(120), candles[2].StartTime);
            Assert.AreEqual(baseTime.AddSeconds(180), candles[2].EndTime);

            // Candle 4
            Assert.AreEqual(candles[2].Close, candles[3].Open);
            Assert.AreEqual(135m, candles[3].High);
            Assert.AreEqual(125m, candles[3].Low);
            Assert.AreEqual(135m, candles[3].Close);
            Assert.AreEqual(baseTime.AddSeconds(180), candles[3].StartTime);
            Assert.AreEqual(baseTime.AddSeconds(240), candles[3].EndTime);
        }

        [TestMethod]
        public void CreateCandlesFromTimeSeries_EmptyInput_ReturnsEmptyList()
        {
            var manager = new ArtificialCandlestickManager(
                60,
                CECandlestickTimeFrame.FiveMinutes,
                CEExchangeType.Gemini,
                "BTCUSD"
            );
            var result = manager.CreateCandlesFromTimeSeries(new List<CECandlestick>());
            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public void CreateCandlesFromTimeSeries_SingleCandle_ReturnsOneCandle()
        {
            var candle = new CECandlestick
            {
                StartTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                EndTime = new DateTime(2024, 1, 1, 0, 1, 0, DateTimeKind.Utc),
                Open = 100,
                High = 110,
                Low = 90,
                Close = 105,
                BaseVolume = 1.5m,
                QuoteVolume = 1500m,
            };
            var manager = new ArtificialCandlestickManager(
                60,
                CECandlestickTimeFrame.FiveMinutes,
                CEExchangeType.Gemini,
                "BTCUSD"
            );
            var result = manager.CreateCandlesFromTimeSeries(new List<CECandlestick> { candle });
            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(100, result[0].Open);
            Assert.AreEqual(110, result[0].High);
            Assert.AreEqual(90, result[0].Low);
            Assert.AreEqual(105, result[0].Close);
            Assert.AreEqual(1.5m, result[0].BaseVolume);
            Assert.AreEqual(1500m, result[0].QuoteVolume);
        }

        [TestMethod]
        public void CreateCandlesFromTimeSeries_MultipleCandles_AggregatesCorrectly()
        {
            var candles = new List<CECandlestick>
            {
                new CECandlestick
                {
                    StartTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    EndTime = new DateTime(2024, 1, 1, 0, 1, 0, DateTimeKind.Utc),
                    Open = 100,
                    High = 110,
                    Low = 100,
                    Close = 105,
                    BaseVolume = 1,
                    QuoteVolume = 1000,
                },
                new CECandlestick
                {
                    StartTime = new DateTime(2024, 1, 1, 0, 1, 0, DateTimeKind.Utc),
                    EndTime = new DateTime(2024, 1, 1, 0, 2, 0, DateTimeKind.Utc),
                    Open = 105,
                    High = 115,
                    Low = 104,
                    Close = 110,
                    BaseVolume = 2,
                    QuoteVolume = 2100,
                },
                new CECandlestick
                {
                    StartTime = new DateTime(2024, 1, 1, 0, 2, 0, DateTimeKind.Utc),
                    EndTime = new DateTime(2024, 1, 1, 0, 3, 0, DateTimeKind.Utc),
                    Open = 110,
                    High = 120,
                    Low = 109,
                    Close = 115,
                    BaseVolume = 3,
                    QuoteVolume = 3300,
                },
            };
            var manager = new ArtificialCandlestickManager(
                60,
                CECandlestickTimeFrame.FiveMinutes,
                CEExchangeType.Gemini,
                "BTCUSD"
            );
            var result = manager.CreateCandlesFromTimeSeries(candles);

            Assert.AreEqual(1, result.Count);
            var agg = result[0];
            Assert.AreEqual(100, agg.Open);
            Assert.AreEqual(120, agg.High);
            Assert.AreEqual(100, agg.Low);
            Assert.AreEqual(115, agg.Close);
            Assert.AreEqual(6, agg.BaseVolume);
            Assert.AreEqual(6400, agg.QuoteVolume);
            Assert.AreEqual(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), agg.StartTime);
            Assert.AreEqual(new DateTime(2024, 1, 1, 0, 5, 0, DateTimeKind.Utc), agg.EndTime);
        }

        [TestMethod]
        public void CreateCandlesFromTimeSeries_CandlesAcrossBoundaries_CreatesMultipleAggregates()
        {
            var candles = new List<CECandlestick>
            {
                new CECandlestick
                {
                    StartTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    EndTime = new DateTime(2024, 1, 1, 0, 1, 0, DateTimeKind.Utc),
                    Open = 100,
                    High = 110,
                    Low = 100,
                    Close = 105,
                    BaseVolume = 1,
                    QuoteVolume = 1000,
                },
                new CECandlestick
                {
                    StartTime = new DateTime(2024, 1, 1, 0, 5, 0, DateTimeKind.Utc),
                    EndTime = new DateTime(2024, 1, 1, 0, 6, 0, DateTimeKind.Utc),
                    Open = 106,
                    High = 112,
                    Low = 105,
                    Close = 108,
                    BaseVolume = 2,
                    QuoteVolume = 2000,
                },
            };
            var manager = new ArtificialCandlestickManager(
                60,
                CECandlestickTimeFrame.FiveMinutes,
                CEExchangeType.Gemini,
                "BTCUSD"
            );
            var result = manager.CreateCandlesFromTimeSeries(candles);

            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(100, result[0].Open);
            Assert.AreEqual(106, result[1].Open);
        }
    }
}
