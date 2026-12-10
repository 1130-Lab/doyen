using System.Text.Json.Serialization;

namespace CrossExchange.Stocks.Json
{
    // Place Order Request
    public class LimePlaceOrderRequest
    {
        [JsonPropertyName("account_number")]
        public string AccountNumber { get; set; }

        [JsonPropertyName("symbol")]
        public string Symbol { get; set; }

        [JsonPropertyName("quantity")]
        public decimal Quantity { get; set; }

        [JsonPropertyName("price")]
        public decimal? Price { get; set; }

        [JsonPropertyName("time_in_force")]
        public string TimeInForce { get; set; } = "day";

        [JsonPropertyName("order_type")]
        public string OrderType { get; set; } = "market";

        [JsonPropertyName("side")]
        public string Side { get; set; } = "buy";

        [JsonPropertyName("exchange")]
        public string Exchange { get; set; } = "auto";

        [JsonPropertyName("client_order_id")]
        public string ClientOrderId { get; set; }

        [JsonPropertyName("tag")]
        public string Tag { get; set; }

        [JsonPropertyName("legs")]
        public List<LimeOrderLeg> Legs { get; set; }
    }

    // Order Leg (for multi-leg orders)
    public class LimeOrderLeg
    {
        [JsonPropertyName("symbol")]
        public string Symbol { get; set; }

        [JsonPropertyName("quantity")]
        public decimal Quantity { get; set; }

        [JsonPropertyName("side")]
        public string Side { get; set; }
    }

    // Place Order Response
    public class LimePlaceOrderResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public string OrderId { get; set; }
    }

    // Order Details
    public class LimeOrderDetails
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("account_number")]
        public string AccountNumber { get; set; }

        [JsonPropertyName("symbol")]
        public string Symbol { get; set; }

        [JsonPropertyName("quantity")]
        public decimal Quantity { get; set; }

        [JsonPropertyName("filled_quantity")]
        public decimal FilledQuantity { get; set; }

        [JsonPropertyName("price")]
        public decimal? Price { get; set; }

        [JsonPropertyName("average_price")]
        public decimal? AveragePrice { get; set; }

        [JsonPropertyName("time_in_force")]
        public string TimeInForce { get; set; }

        [JsonPropertyName("order_type")]
        public string OrderType { get; set; }

        [JsonPropertyName("side")]
        public string Side { get; set; }

        [JsonPropertyName("exchange")]
        public string Exchange { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("client_order_id")]
        public string ClientOrderId { get; set; }

        [JsonPropertyName("tag")]
        public string Tag { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonPropertyName("updated_at")]
        public DateTime UpdatedAt { get; set; }

        [JsonPropertyName("legs")]
        public List<LimeOrderLeg> Legs { get; set; }
    }

    // Get Order Details Response
    public class LimeOrderDetailsResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public LimeOrderDetails Data { get; set; }
    }

    // Get Active Orders Response
    public class LimeActiveOrdersResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public List<LimeOrderDetails> Data { get; set; }
    }

    // Cancel Order Response
    public class LimeCancelOrderResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }
    }

    // Account Information
    public class LimeAccount
    {
        [JsonPropertyName("account_number")]
        public string AccountNumber { get; set; }

        [JsonPropertyName("account_type")]
        public string AccountType { get; set; }

        [JsonPropertyName("cash_balance")]
        public decimal CashBalance { get; set; }

        [JsonPropertyName("buying_power")]
        public decimal BuyingPower { get; set; }

        [JsonPropertyName("equity")]
        public decimal Equity { get; set; }

        [JsonPropertyName("margin_requirement")]
        public decimal MarginRequirement { get; set; }
    }

    // Account Response
    public class LimeAccountResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public LimeAccount Data { get; set; }
    }

    // Quote Data
    public class LimeQuote
    {
        [JsonPropertyName("symbol")]
        public string Symbol { get; set; }

        [JsonPropertyName("bid")]
        public decimal Bid { get; set; }

        [JsonPropertyName("ask")]
        public decimal Ask { get; set; }

        [JsonPropertyName("last")]
        public decimal Last { get; set; }

        [JsonPropertyName("bid_size")]
        public decimal BidSize { get; set; }

        [JsonPropertyName("ask_size")]
        public decimal AskSize { get; set; }

        [JsonPropertyName("last_size")]
        public decimal LastSize { get; set; }

        [JsonPropertyName("volume")]
        public decimal Volume { get; set; }

        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }
    }

    // Quote Response
    public class LimeQuoteResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public LimeQuote Data { get; set; }
    }

    // Error Response
    public class LimeErrorResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("error")]
        public string Error { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }

        [JsonPropertyName("code")]
        public int Code { get; set; }
    }

    // Validate Order Response
    public class LimeValidateOrderResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }
    }

    // Fee Estimate Request
    public class LimeFeeEstimateRequest
    {
        [JsonPropertyName("account_number")]
        public string AccountNumber { get; set; }

        [JsonPropertyName("symbol")]
        public string Symbol { get; set; }

        [JsonPropertyName("quantity")]
        public decimal Quantity { get; set; }

        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("side")]
        public string Side { get; set; }
    }

    // Fee Estimate Response
    public class LimeFeeEstimateResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public LimeFeeEstimate Data { get; set; }
    }

    public class LimeFeeEstimate
    {
        [JsonPropertyName("commission")]
        public decimal Commission { get; set; }

        [JsonPropertyName("sec_fee")]
        public decimal SecFee { get; set; }

        [JsonPropertyName("taf_fee")]
        public decimal TafFee { get; set; }

        [JsonPropertyName("total_fee")]
        public decimal TotalFee { get; set; }
    }
}
