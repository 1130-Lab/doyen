/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Models.Enums;
using Serilog;
using System.ComponentModel;
using System.Text.Json.Serialization;

namespace CrossExchange.Doyen.Models
{
    public class DoyenAccount
    {
        private static readonly ILogger _logger = Log.ForContext<DoyenAccount>();
        
        [Category("Account")]
        public string? AccountName { get; set; }

        [Category("Exchange")]
        public CEExchangeType Exchange { get; set; }

        [Category("Exchange")]
        public string? PublicAPIKey { get; set; }

        [Category("Exchange")]
        public string? PrivateAPIKey { get; set; }

        [Category("Exchange")]
        public string? HelpUrl { get; set; }

        [Category("Exchange")]
        public string? WebsiteUrl { get; set; }

        [Category("Exchange")]
        public bool Enabled { get; set; }

        [Category("Exchange")]
        public bool GetSymbols { get; set; }

        [Category("Exchange")]
        public bool OrderBookEnabled { get; set; }

        [Category("Exchange")]
        public bool TimeSalesEnabled { get; set; }

        [Category("Exchange")]
        public bool ChartingEnabled { get; set; }

        [Category("Exchange")]
        public bool TradingEnabled { get; set; }

        [Browsable(false)]
        [JsonIgnore]
        internal DoyenExchange? ExchangeClient { get; set; }

        internal void Copy(DoyenAccount other)
        {
            if (other == null)
            {
                _logger.Warning("Cannot copy account: source account is null");
                return;
            }
            
            _logger.Debug("Copying account configuration from {SourceAccount} to {TargetAccount}", 
                other.AccountName, AccountName);
                
            AccountName = other.AccountName;
            Exchange = other.Exchange;
            HelpUrl = other.HelpUrl;
            WebsiteUrl = other.WebsiteUrl;
            PublicAPIKey = other.PublicAPIKey;
            PrivateAPIKey = other.PrivateAPIKey;
            Enabled = other.Enabled;
            GetSymbols = other.GetSymbols;
            OrderBookEnabled = other.OrderBookEnabled;
            TimeSalesEnabled = other.TimeSalesEnabled;
            ChartingEnabled = other.ChartingEnabled;
            TradingEnabled = other.TradingEnabled;
            // Do not copy ExchangeClient reference
        }
    }
}
