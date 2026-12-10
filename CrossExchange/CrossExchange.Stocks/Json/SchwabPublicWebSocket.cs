using CrossExchange.Stocks.Exchange;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Bcpg.OpenPgp;
using SchwabApiCS;
using System.Text.Json.Serialization;
using static SchwabApiCS.Streamer;

namespace CrossExchange.Stocks.Json
{
    public class SchwabBaseRequest
    {
        [JsonPropertyName("service")]
        protected string Service;
        [JsonPropertyName("requestid")]
        public required int RequestId { get; set; }
        [JsonPropertyName("command")]
        protected string Command;

        public SchwabBaseRequest()
        {
            Service = string.Empty;
            RequestId = 0;
            Command = string.Empty;
        }
    }

    public class SchwabBaseResponse
    {
        [JsonPropertyName("service")]
        public required string Service { get; set; }
        [JsonPropertyName("requestid")]
        public required string RequestId { get; set; }
        [JsonPropertyName("status")]
        public required string Status { get; set; }
        [JsonPropertyName("content")]
        public required SchwabContentBase Content { get; set; }
    }

    public enum ResponseCode
    {
        SUCCESS = 0,
        LOGIN_DENIED = 3,
        UNKNOWN_FAILURE = 9,
        SERVICE_NOT_AVAILABLE = 11,
        CLOSE_CONNECTION = 12,
        REACHED_SYMBOL_LIMIT = 14,
        STREAM_CONN_NOT_FOUND = 20,
        BAD_COMMAND_FORMAT,
        FAILED_COMMAND_SUBS,
        FAILED_COMMAND_UNSUBS,
        FAILED_COMMAND_ADD,
        FAILED_COMMAND_VIEW,
        SUCCEEDED_COMMAND_SUBS,
        SUCCEEDED_COMMAND_UNSUBS,
        SUCCEEDED_COMMAND_ADD,
        SUCCEEDED_COMMAND_VIEW,
        STOP_STREAMING
    }

    public class SchwabContentBase
    {
        [JsonPropertyName("code")]
        public required ResponseCode Code { get; set; }
        [JsonPropertyName("msg")]
        public required string Message { get; set; }
    }

    public class SchwabLoginRequest : SchwabBaseRequest
    {
        public SchwabLoginRequest()
        {
            Service = "ADMIN";
            Command = "LOGIN";
        }

        [JsonPropertyName("parameters")]
        public required SchwabLoginParameters Parameters { get; set; }
    }

    public class SchwabLoginParameters
    {
        [JsonPropertyName("Authorization")]
        public required string Authorization { get; set; }
        [JsonPropertyName("SchwabClientChannel")]
        public required string Channel { get; set; }
        [JsonPropertyName("SchwabClientFunctionId")]
        public required string FunctionId { get; set; }
    }

    public class SchwabLoginResponse : SchwabBaseResponse
    {
        
    }

    public class SchwabLogoutRequest : SchwabBaseRequest
    {
        public SchwabLogoutRequest()
        {
            Service = "ADMIN";
            Command = "LOGOUT";
        }
    }

    public class SchwabLogoutResponse : SchwabBaseResponse
    {
    }

    public enum SchwabCommand
    {
        SUBS,
        ADDD,
        UNSUBS,
        VIEW
    }

    #region Level One Equities

    public class SchwabL1EquitiesRequest : SchwabBaseRequest
    {
        public SchwabL1EquitiesRequest(SchwabCommand command)
        {
            Service = "LEVELONE_EQUITIES";
            Command = command.ToString();
        }

        [JsonPropertyName("parameters")]
        public required SchwabL1EquityParameters Parameters { get; set; }
    }

    public class SchwabL1EquityParameters
    {
        [JsonPropertyName("keys")]
        public required string Keys;
        [JsonPropertyName("fields")]
        public string Fields => L1Fields != null ? string.Join(",", L1Fields) : string.Empty;
        [JsonIgnore]
        public LevelOneEquity.Fields[]? L1Fields { get; set; }
    }

    public class SchwabL1Data
    {
        [JsonPropertyName("service")]
        public required string Service { get; set; }
        [JsonPropertyName("timestamp")]
        public required long Timestamp { get; set; }
        [JsonPropertyName("command")]
        public required string Command { get; set; }
        [JsonPropertyName("content")]
        public required SchwabL1DataContent Content { get; set; }

    }

    public class SchwabL1DataContent
    {
        public required string Key { get; set; }
        public required bool Delayed { get; set; }
        public required string AssetMainType { get; set; }
        public required string AssetSubType { get; set; }
        public required string Cusip { get; set; }
        [JsonPropertyName("1")]
        public double BidPrice { get; set; }
        [JsonPropertyName("2")]
        public double AskPrice { get; set; }
        [JsonPropertyName("3")]
        public double LastTradePrice { get; set; }
        [JsonPropertyName("4")]
        public int BidSize { get; set; }
        [JsonPropertyName("5")]
        public int AskSize { get; set; }
        [JsonPropertyName("6")]
        public char AskExchange { get; set; }
        [JsonPropertyName("7")]
        public char BidExchange { get; set; }
        [JsonPropertyName("8")]
        public long TotalVolume { get; set; }
        [JsonPropertyName("9")]
        public long LastTradeSize { get; set; }
        [JsonPropertyName("10")]
        public double HighPrice { get; set; }
        [JsonPropertyName("11")]
        public double LowPrice { get; set; }
        [JsonPropertyName("12")]
        public double ClosePrice { get; set; }
        [JsonPropertyName("13")]
        public char PrimaryListingExchange { get; set; }
        [JsonPropertyName("14")]
        public bool Marginable { get; set; }
        [JsonPropertyName("15")]
        public string? Description { get; set; }
        [JsonPropertyName("16")]
        public char LastTradeExchange { get; set; }
        [JsonPropertyName("17")]
        public double OpenPrice { get; set; }
        [JsonPropertyName("18")]
        public double NetChange { get; set; }
        [JsonPropertyName("19")]
        public double YearHigh { get; set; }
        [JsonPropertyName("20")]
        public double YearLow { get; set; }
        [JsonPropertyName("21")]
        public double PeRatio { get; set; }
        [JsonPropertyName("22")]
        public double AnnualDividend { get; set; }
        [JsonPropertyName("23")]
        public double DividendYield { get; set; }
        [JsonPropertyName("24")]
        public double NetAssetValue { get; set; }
        [JsonPropertyName("25")]
        public string? ExchangeName { get; set; }
        [JsonPropertyName("26")]
        public string? DividendDate { get; set; }
        [JsonPropertyName("27")]
        public bool RegularMarketQuote { get; set; }
        [JsonPropertyName("28")]
        public bool RegularMarketTrade { get; set; }
        [JsonPropertyName("29")]
        public double RegularMarketLastPrice { get; set; }
        [JsonPropertyName("30")]
        public double RegularMarketLastSize { get; set; }
        [JsonPropertyName("31")]
        public double RegularMarketNetChange { get; set; }
        /// <summary>
        /// Indicates a symbols current trading status, Normal, Halted, Closed
        /// </summary>
        [JsonPropertyName("32")]
        public string? SecurityStatus { get; set; }
        [JsonPropertyName("33")]
        public double MarkPrice { get; set; }
        /// <summary>
        /// Last time a bid or ask updated in milliseconds since Epoch
        /// The difference, measured in milliseconds, between the time an event occurs and midnight, January 1, 1970 UTC.
        /// </summary>
        [JsonPropertyName("34")]
        public long QuoteTimeInLong { get; set; }
        /// <summary>
        /// Last trade time in milliseconds since Epoch
        /// The difference, measured in milliseconds, between the time an event occurs and midnight, January 1, 1970 UTC.
        /// </summary>
        [JsonPropertyName("35")]
        public long TradeTimeInLong { get; set; }
        /// <summary>
        /// Regular market trade time in milliseconds since Epoch
        /// The difference, measured in milliseconds, between the time an event occurs and midnight, January 1, 1970 UTC.
        /// </summary>
        [JsonPropertyName("36")]
        public long RegularMarketTradeTimeInLong { get; set; }
        /// <summary>
        /// Last bid time in milliseconds since Epoch
        /// The difference, measured in milliseconds, between the time an event occurs and midnight, January 1, 1970 UTC.
        /// </summary>
        [JsonPropertyName("37")]
        public long BidTime { get; set; }
        /// <summary>
        /// Last ask time in milliseconds since Epoch
        /// The difference, measured in milliseconds, between the time an event occurs and midnight, January 1, 1970 UTC.
        /// </summary>
        [JsonPropertyName("38")]
        public long AskTime { get; set; }
        [JsonPropertyName("39")]
        public string? AskMarketIdentifierCode { get; set; }
        [JsonPropertyName("40")]
        public string? BidMarketIdentifierCode { get; set; }
        [JsonPropertyName("41")]
        public string? LastMarketIdentifierCode { get; set; }
        [JsonPropertyName("42")]
        public double NetPercentChange { get; set; }
        [JsonPropertyName("43")]
        public double RegularMarketPercentChange { get; set; }
        [JsonPropertyName("44")]
        public double MarkPriceNetChange { get; set; }
        [JsonPropertyName("45")]
        public double MarkPricePercentChange { get; set; }
        /// <summary>
        /// -1 = NULL
        /// >= 0 is valid quantity
        /// </summary>
        [JsonPropertyName("46")]
        public int HardToBorrowQuantity { get; set; }
        /// <summary>
        /// null = NULL
        /// valid range = -99,999.999 to +99,999.999
        /// </summary>
        [JsonPropertyName("47")]
        public double? HardToBorrowFeeRate { get; set; }
        /// <summary>
        /// -1 = NULL
        /// 1 = true
        /// 0 = false
        /// </summary>
        [JsonPropertyName("48")]
        public int HardToBorrow { get; set; }
        /// <summary>
        /// -1 = NULL
        /// 1 = true
        /// 0 = false
        /// </summary>
        [JsonPropertyName("49")]
        public int Shortable { get; set; }
        [JsonPropertyName("50")]
        public double PostMarketNetChange { get; set; }
        [JsonPropertyName("51")]
        public double PostMarketPercentChange { get; set; }
    }

    #endregion

    public enum SchwabBook
    {
        NYSE_BOOK,
        NASDAQ_BOOK,
        OPTIONS_BOOK
    }

    public enum BookFields
    {
        Symbol,
        MarketSnapshotTime,
        BidSideLevels,
        AskSideLevels
    }

    public enum BookLevelFields
    {
        Price,
        Size,
        MarketMakerCount,
        MarketMakers
    }

    public enum MarketMakerFields
    {
        MarketMakerId,
        MarketMakerSize,
        MarketMakerQuoteTime
    }

    public class SchwabBookRequest : SchwabBaseRequest
    {
        public SchwabBookRequest(SchwabBook book, SchwabCommand command)
        {
            Service = book.ToString();
            Command = command.ToString();
        }

        [JsonPropertyName("parameters")]
        public required SchwabBookParameters Parameters { get; set; }
    }

    public class SchwabBookParameters
    {
        [JsonPropertyName("keys")]
        public required string Keys { get; set; }
        [JsonPropertyName("fields")]
        public string Fields => BookFields != null ? string.Join(",", BookFields) : string.Empty;
        [JsonPropertyName("fields")]
        public BookFields[]? BookFields { get; set; }
    }

    public class SchwabBookData
    {
        [JsonPropertyName("service")]
        public required string Service { get; set; }
        [JsonPropertyName("timestamp")]
        public required long Timestamp { get; set; }
        [JsonPropertyName("command")]
        public required string Command { get; set; }
        [JsonPropertyName("content")]
        public required SchwabBookDataContent Content { get; set; }
    }

    public class SchwabBookDataContent
    {
        public required string Key { get; set; }
        [JsonPropertyName("1")]
        public long MarketSnapshotTime { get; set; }
        [JsonPropertyName("2")]
        public required List<SchwabBookLevel> BidSideLevels { get; set; }
        [JsonPropertyName("3")]
        public required List<SchwabBookLevel> AskSideLevels { get; set; }
    }

    public class SchwabBookLevel
    {
        [JsonPropertyName("0")]
        public double Price { get; set; }
        [JsonPropertyName("1")]
        public int Size { get; set; }
        [JsonPropertyName("2")]
        public int MarketMakerCount { get; set; }
        [JsonPropertyName("3")]
        public List<SchwabMarketMaker>? MarketMakers { get; set; }
    }

    public class SchwabMarketMaker
    {
        [JsonPropertyName("0")]
        public string MarketMakerId { get; set; } = string.Empty;
        [JsonPropertyName("1")]
        public int MarketMakerSize { get; set; }
        [JsonPropertyName("2")]
        public long MarketMakerQuoteTime { get; set; }
    }
}
