/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Text.Json.Serialization;
using Drasil.VenueSharp.Messages;

namespace Drasil.VenueSharp.Models
{
    public class DrasilAccount
    {
        public required string Name { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public WebsocketExchange Exchange { get; set; }

        public required string BaseAsset { get; set; }

        public string? PublicAPIKey { get; set; }

        public string? PrivateAPIKey { get; set; }

        public bool Enabled { get; set; } = true;

        public void Copy(DrasilAccount other)
        {
            Name = other.Name;
            Exchange = other.Exchange;
            PublicAPIKey = other.PublicAPIKey;
            PrivateAPIKey = other.PrivateAPIKey;
            Enabled = other.Enabled;
        }

        public static DrasilExchange CreateExchange(DrasilAccount account)
        {
            return account.Exchange switch
            {
                WebsocketExchange.BinanceUS => new DrasilExchangeBinanceUS(account),
                WebsocketExchange.Kraken => new DrasilExchangeKraken(account),
                WebsocketExchange.Gemini => new DrasilExchangeGemini(account),
                WebsocketExchange.CryptoCom => new DrasilExchangeCom(account),
                WebsocketExchange.Coinbase => new DrasilExchangeCoinbase(account),
                _ => throw new NotSupportedException(
                    $"Exchange type {account.Exchange} is not supported"
                ),
            };
        }
    }
}
