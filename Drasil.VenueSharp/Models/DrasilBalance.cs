/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using CrossExchange.Models;
using Drasil.VenueSharp.Messages;
using Drasil.VenueSharp.Utilities;
using Newtonsoft.Json;
using Serilog;

namespace Drasil.VenueSharp.Models
{
    public class DrasilBalance : INotifyPropertyChanged
    {
        private static readonly ILogger _logger = Log.ForContext<DrasilBalance>();

        public event PropertyChangedEventHandler? PropertyChanged;

        private decimal _available;
        private decimal _locked;
        private CEQuote? _exchangeRate;
        private Dictionary<string, decimal> _orderBalanceUpdateTable { get; init; } =
            new Dictionary<string, decimal>();

        public byte Exchange { get; set; }
        public uint InstrumentId { get; set; }
        public string? Symbol { get; set; }

        public decimal Available
        {
            get => _available;
            set
            {
                if (Symbol == null)
                {
                    _available = default;
                }
                else if (_available != value)
                {
                    _available = value;
                    OnPropertyChanged(nameof(Available));
                    OnPropertyChanged(nameof(Total));
                    OnPropertyChanged(nameof(Balance));
                    OnPropertyChanged(nameof(Value));
                }
            }
        }

        public decimal Locked
        {
            get => _locked;
            set
            {
                if (Symbol == null)
                    _locked = default;
                if (_locked != value)
                {
                    _locked = value;
                    OnPropertyChanged(nameof(Locked));
                    OnPropertyChanged(nameof(Total));
                    OnPropertyChanged(nameof(Balance));
                    OnPropertyChanged(nameof(Value));
                }
            }
        }

        public decimal Total
        {
            get
            {
                if (Symbol == null)
                    return default;
                return Available + Locked;
            }
        }

        public decimal Value => GetValuationMethod(_exchangeRate!);

        public decimal Balance => GetBalance(false);

        public readonly string BaseAsset;

        private bool? _isBaseAsset = null;

        [JsonIgnore]
        public bool IsBaseAsset
        {
            get
            {
                if (_isBaseAsset == null && Symbol != null)
                {
                    _isBaseAsset = SymbolMapperUtilities.IsUSDSymbol(Symbol);
                }
                return _isBaseAsset ?? false;
            }
        }

        [Editable(false)]
        public decimal CostBasis { get; set; }

        [Editable(false)]
        public decimal PnL => Value - CostBasis;

        private string? _exchangeRatePair = null;
        public string? ExchangeRatePair
        {
            get { return _exchangeRatePair; }
        }

        [JsonIgnore, Browsable(false), Editable(false)]
        public CEQuote? ExchangeRate
        {
            get => _exchangeRate;
            set
            {
                _exchangeRate = value;
                OnPropertyChanged(nameof(ExchangeRate));
                OnPropertyChanged(nameof(Balance));
                OnPropertyChanged(nameof(Value));
            }
        }

        private DrasilExchange? _exchange;

        public DrasilBalance()
        {
            BaseAsset = "USD";
        }

        public DrasilBalance(DrasilExchange? exchange)
        {
            _exchange = exchange;
            BaseAsset = exchange?.Configuration.BaseAsset ?? "USD";
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void UpdateWithOrder(decimal lockedQuantity)
        {
            _logger.Debug(
                "Updating balance with order: {LockedQuantity} for symbol {Symbol}",
                lockedQuantity,
                Symbol
            );
            Locked += lockedQuantity;
            Available -= lockedQuantity;
        }

        public void UpdateWithTrade(string orderId, decimal fillQuantity)
        {
            _logger.Debug(
                "Updating balance with trade: OrderId {OrderId}, FillQuantity {FillQuantity} for symbol {Symbol}",
                orderId,
                fillQuantity,
                Symbol
            );

            if (_orderBalanceUpdateTable.TryGetValue(orderId, out decimal existingFill))
            {
                Available -= existingFill;
                existingFill = fillQuantity;
            }
            else
            {
                _orderBalanceUpdateTable.Add(orderId, fillQuantity);
            }
            Available += fillQuantity;
        }

        public decimal GetBalance(bool permute)
        {
            if (Symbol == null)
            {
                if (IsDefault())
                    return 0m;
                else
                {
                    _logger.Error(
                        "Cannot calculate balance: Symbol cannot be null for account {Exchange}",
                        Exchange
                    );
                    throw new Exception("Symbol cannot be null.");
                }
            }

            if (!IsBaseAsset && GetExchangeRate() == null)
            {
                return 0m;
            }

            if (SymbolMapperUtilities.IsUSDSymbol(Symbol))
            {
                return Total;
            }
            else if (ExchangeRate != null)
            {
                return Total * GetValuationMethod(ExchangeRate);
            }
            else
            {
                _logger.Error(
                    "Cannot calculate balance: Exchange rate is not available for symbol {Symbol}",
                    Symbol
                );
                throw new Exception("Exchange rate is not available for this symbol.");
            }
        }

        public BalanceUpdateMsg GetBalanceUpdateMsg()
        {
            return new BalanceUpdateMsg
            {
                Exchange = this.Exchange,
                InstrumentId = this.InstrumentId,
                AvailableQuantity = Globals.ScaleValue(this.Available),
                LockedQuantity = Globals.ScaleValue(this.Locked),
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };
        }

        public CEQuote? GetExchangeRate()
        {
            if (ExchangeRate != null)
                return ExchangeRate;
            if (_exchange == null)
            {
                _logger.Error(
                    "Cannot get exchange rate: Exchange is not set for symbol {Symbol}",
                    Symbol
                );
                throw new Exception("Exchange is not set.");
            }
            if (Symbol == null)
            {
                _logger.Error(
                    "Cannot get exchange rate: Symbol is not set for account {Exchange}",
                    Exchange
                );
                throw new Exception("Symbol is not set.");
            }

            string baseSymbol = Symbol;
            string quoteSymbol = BaseAsset;
            string firstPair = $"{baseSymbol}-{quoteSymbol}";
            string secondPair = $"{quoteSymbol}-{baseSymbol}";

            if (_exchange.SymbolQuotesTable.TryGetValue(firstPair, out CEQuote? quote))
            {
                _exchangeRatePair = firstPair;
                ExchangeRate = quote;
                _logger.Debug(
                    "Found exchange rate for {Symbol}: {Pair} = {Rate}",
                    Symbol,
                    firstPair,
                    quote.Last
                );
            }
            else if (_exchange.SymbolQuotesTable.TryGetValue(secondPair, out quote))
            {
                _exchangeRatePair = secondPair;
                ExchangeRate = new CEQuote
                {
                    Bid = 1m / quote.Ask,
                    Ask = 1m / quote.Bid,
                    Last = 1m / quote.Last,
                };
                _logger.Debug(
                    "Found inverted exchange rate for {Symbol}: {Pair} = {Rate}",
                    Symbol,
                    secondPair,
                    ExchangeRate.Last
                );
            }
            return ExchangeRate;
        }

        private decimal GetValuationMethod(CEQuote quote)
        {
            if (IsBaseAsset)
                return 1m;
            return quote == null ? 0m : (quote.Bid + quote.Ask) / 2m;
        }

        private bool IsDefault()
        {
            // This method checks if all properties of DoyenBalance are default values.
            return _available == default
                && _locked == default
                && _exchangeRate == default
                && Exchange == default
                && Symbol == default
                && CostBasis == default;
        }
    }
}
