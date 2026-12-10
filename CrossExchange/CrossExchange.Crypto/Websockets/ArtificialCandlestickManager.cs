using System.Collections.ObjectModel;
using CrossExchange.Models;
using CrossExchange.Models.Enums;

namespace CrossExchange.Crypto.Websockets
{
    public class ArtificialCandlestickManager
    {
        private DateTimeOffset? _baseCandleStartTime = null;
        private DateTimeOffset? _baseCandleEndTime = null;
        private readonly CECandlestickTimeFrame _timeframe;
        private readonly int _targetFrequency;
        private readonly int _baseFrequency;
        private readonly CEExchangeType _exchange;
        private readonly string _symbol;

        public int BaseFrequency => _baseFrequency;
        public int TargetFrequency => _targetFrequency;
        public CECandlestickTimeFrame CECandlestickTimeFrame => _timeframe;

        private List<CECandlestick> _candlesticks = new List<CECandlestick>();
        private CECandlestick? _currentCandle;
        public CECandlestick? CurrentCandle => _currentCandle;

        public ReadOnlyCollection<CECandlestick> Candlesticks =>
            new ReadOnlyCollection<CECandlestick>(_candlesticks.Append(_currentCandle).ToList());

        public ArtificialCandlestickManager(
            int baseFrequency,
            CECandlestickTimeFrame timeframe,
            CEExchangeType exchange,
            string symbol
        )
        {
            _baseFrequency = baseFrequency;
            switch (timeframe)
            {
                case CECandlestickTimeFrame.OneMinute:
                    _targetFrequency = 60;
                    break;
                case CECandlestickTimeFrame.FiveMinutes:
                    _targetFrequency = 300;
                    break;
                case CECandlestickTimeFrame.FifteenMinutes:
                    _targetFrequency = 900;
                    break;
                case CECandlestickTimeFrame.OneHour:
                    _targetFrequency = 3600;
                    break;
                case CECandlestickTimeFrame.FourHours:
                    _targetFrequency = 14400;
                    break;
                case CECandlestickTimeFrame.OneDay:
                    _targetFrequency = 86400;
                    break;
            }
            _timeframe = timeframe;
            _exchange = exchange;
            _symbol = symbol;
            _candlesticks = new List<CECandlestick>();
        }

        public void LoadCandlesFromTimeSeries(Dictionary<DateTimeOffset, decimal> values)
        {
            _candlesticks = CreateCandlesFromTimeSeries(values);
        }

        public List<CECandlestick> CreateCandlesFromTimeSeries(
            Dictionary<DateTimeOffset, decimal> values
        )
        {
            if (values == null || values.Count == 0)
                return new List<CECandlestick>();

            var sorted = values.OrderBy(kvp => kvp.Key).ToList();
            var result = new List<CECandlestick>();

            DateTimeOffset? currentStart = null;
            DateTimeOffset? currentEnd = null;
            decimal open = 0,
                high = 0,
                low = 0,
                close = 0;

            foreach (var kvp in sorted)
            {
                if (currentStart == null)
                {
                    currentStart = kvp.Key;
                    currentEnd = currentStart.Value.AddSeconds(_targetFrequency);
                    open = high = low = close = kvp.Value;
                }
                else if (kvp.Key >= currentEnd)
                {
                    result.Add(
                        new CECandlestick
                        {
                            StartTime = currentStart.Value,
                            EndTime = currentEnd.Value,
                            Open = open,
                            High = high,
                            Low = low,
                            Close = close,
                            BaseVolume = 0,
                            ReceivedTimestamp = currentEnd.Value,
                            Exchange = _exchange,
                            Symbol = _symbol,
                            Timeframe = _timeframe,
                        }
                    );

                    // Start new candle
                    while (kvp.Key >= currentEnd)
                    {
                        currentStart = currentEnd;
                        currentEnd = currentStart.Value.AddSeconds(_targetFrequency);
                    }
                    open = high = low = close;
                }
                if (kvp.Value > high)
                    high = kvp.Value;
                if (kvp.Value < low)
                    low = kvp.Value;
                close = kvp.Value;
            }

            // Add last candle
            if (currentStart != null)
            {
                result.Add(
                    new CECandlestick
                    {
                        StartTime = currentStart.Value,
                        EndTime = currentEnd.Value,
                        Open = open,
                        High = high,
                        Low = low,
                        Close = close,
                        BaseVolume = 0,
                        ReceivedTimestamp = currentEnd.Value,
                        Exchange = _exchange,
                        Symbol = _symbol,
                        Timeframe = _timeframe,
                    }
                );
            }

            return result;
        }

        public List<CECandlestick> CreateCandlesFromTimeSeries(List<CECandlestick> inputCandles)
        {
            if (inputCandles == null || inputCandles.Count == 0)
                return new List<CECandlestick>();

            var sorted = inputCandles.OrderBy(c => c.StartTime).ToList();
            var result = new List<CECandlestick>();

            DateTimeOffset? currentStart = null;
            DateTimeOffset? currentEnd = null;
            decimal open = 0,
                high = 0,
                low = 0,
                close = 0,
                baseVolume = 0,
                quoteVolume = 0;
            bool first = true;

            foreach (var candle in sorted)
            {
                if (currentStart == null)
                {
                    currentStart = GetRoundedTime(candle.StartTime, _targetFrequency);
                    currentEnd = currentStart.Value.AddSeconds(_targetFrequency);
                    open = candle.Open;
                    high = candle.High;
                    low = candle.Low;
                    close = candle.Close;
                    baseVolume = candle.BaseVolume;
                    quoteVolume = candle.QuoteVolume;
                    first = false;
                }
                else if (candle.StartTime >= currentEnd)
                {
                    // Finish previous candle
                    result.Add(
                        new CECandlestick
                        {
                            StartTime = currentStart.Value,
                            EndTime = currentEnd.Value,
                            Open = open,
                            High = high,
                            Low = low,
                            Close = close,
                            BaseVolume = baseVolume,
                            QuoteVolume = quoteVolume,
                            ReceivedTimestamp = currentEnd.Value,
                            Exchange = _exchange,
                            Symbol = _symbol,
                            Timeframe = _timeframe,
                        }
                    );

                    // Advance to next interval
                    while (candle.StartTime >= currentEnd)
                    {
                        currentStart = currentEnd;
                        currentEnd = currentStart.Value.AddSeconds(_targetFrequency);
                    }
                    open = candle.Open;
                    high = candle.High;
                    low = candle.Low;
                    close = candle.Close;
                    baseVolume = candle.BaseVolume;
                    quoteVolume = candle.QuoteVolume;
                }
                else
                {
                    // Aggregate
                    if (candle.High > high)
                        high = candle.High;
                    if (candle.Low < low)
                        low = candle.Low;
                    close = candle.Close;
                    baseVolume += candle.BaseVolume;
                    quoteVolume += candle.QuoteVolume;
                }
            }

            // Add last candle
            if (currentStart != null)
            {
                result.Add(
                    new CECandlestick
                    {
                        StartTime = currentStart.Value,
                        EndTime = currentEnd.Value,
                        Open = open,
                        High = high,
                        Low = low,
                        Close = close,
                        BaseVolume = baseVolume,
                        QuoteVolume = quoteVolume,
                        ReceivedTimestamp = currentEnd.Value,
                        Exchange = _exchange,
                        Symbol = _symbol,
                        Timeframe = _timeframe,
                    }
                );
            }

            return result;
        }

        public void CandleUpdate(DateTimeOffset updateTime, decimal last, decimal volume)
        {
            if (_currentCandle == null)
            {
                if (_baseCandleStartTime == null)
                {
                    _baseCandleStartTime = GetRoundedTime(updateTime, _baseFrequency);
                    _baseCandleEndTime = _baseCandleStartTime?.AddSeconds(_baseFrequency);
                }
                DateTimeOffset roundedStartTime = GetRoundedTime(updateTime, _targetFrequency);
                if (
                    _candlesticks != null
                    && _candlesticks.Count > 0
                    && _candlesticks.Last().StartTime == roundedStartTime
                )
                {
                    _currentCandle = _candlesticks.Last();
                }
                else
                {
                    _currentCandle = new CECandlestick()
                    {
                        StartTime = roundedStartTime,
                        EndTime = roundedStartTime.AddSeconds(_targetFrequency),
                        Open = last,
                        Low = last,
                        High = last,
                        Close = last,
                        BaseVolume = volume,
                        ReceivedTimestamp = updateTime,
                        Exchange = _exchange,
                        Symbol = _symbol,
                        Timeframe = _timeframe,
                        PrecandleVolume = volume,
                    };
                }
            }
            else
            {
                decimal precandleVolume = _currentCandle.BaseVolume;
                if (updateTime >= _baseCandleEndTime)
                {
                    _baseCandleStartTime = GetRoundedTime(updateTime, _baseFrequency);
                    _baseCandleEndTime = _baseCandleStartTime?.AddSeconds(_baseFrequency);
                    _currentCandle.PrecandleVolume = 0;
                }
                if (updateTime >= _currentCandle.EndTime)
                {
                    _candlesticks.Add(_currentCandle.Clone());
                    _currentCandle.Reuse(
                        _currentCandle.EndTime,
                        _currentCandle.EndTime.AddSeconds(_targetFrequency),
                        _currentCandle.Close,
                        _currentCandle.BaseVolume
                    );
                }
            }
            if (last < _currentCandle.Low)
            {
                _currentCandle.Low = last;
            }
            if (last > _currentCandle.High)
            {
                _currentCandle.High = last;
            }
            if (volume - _currentCandle.PrecandleVolume > 0)
            {
                _currentCandle.BaseVolume += volume - _currentCandle.PrecandleVolume;
                _currentCandle.PrecandleVolume = volume;
            }
            _currentCandle.Close = last;
        }

        private DateTimeOffset GetRoundedTime(DateTimeOffset time, int frequency)
        {
            // frequency is in seconds
            var baseTime = new DateTimeOffset(
                time.Year,
                time.Month,
                time.Day,
                time.Hour,
                0,
                0,
                TimeSpan.Zero
            );
            int secondsSinceHour = time.Minute * 60 + time.Second;
            int flooredSeconds = (secondsSinceHour / frequency) * frequency;
            var roundedTime = baseTime.AddSeconds(flooredSeconds);
            return roundedTime;
        }
    }
}
