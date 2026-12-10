using System.Text.Json.Serialization;

namespace CrossExchange.Stocks.Json
{
    // Base websocket message
    public class LimeWebSocketMessage
    {
        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }
    }

    // Order update message
    public class LimeOrderUpdateMessage : LimeWebSocketMessage
    {
        [JsonPropertyName("order_id")]
        public string OrderId { get; set; }

        [JsonPropertyName("client_order_id")]
        public string ClientOrderId { get; set; }

        [JsonPropertyName("account_number")]
        public string AccountNumber { get; set; }

        [JsonPropertyName("symbol")]
        public string Symbol { get; set; }

        [JsonPropertyName("side")]
        public string Side { get; set; }

        [JsonPropertyName("order_type")]
        public string OrderType { get; set; }

        [JsonPropertyName("quantity")]
        public decimal Quantity { get; set; }

        [JsonPropertyName("filled_quantity")]
        public decimal FilledQuantity { get; set; }

        [JsonPropertyName("price")]
        public decimal? Price { get; set; }

        [JsonPropertyName("average_price")]
        public decimal? AveragePrice { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("time_in_force")]
        public string TimeInForce { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonPropertyName("updated_at")]
        public DateTime UpdatedAt { get; set; }
    }

    // Trade execution message
    public class LimeTradeUpdateMessage : LimeWebSocketMessage
    {
        [JsonPropertyName("trade_id")]
        public string TradeId { get; set; }

        [JsonPropertyName("order_id")]
        public string OrderId { get; set; }

        [JsonPropertyName("client_order_id")]
        public string ClientOrderId { get; set; }

        [JsonPropertyName("account_number")]
        public string AccountNumber { get; set; }

        [JsonPropertyName("symbol")]
        public string Symbol { get; set; }

        [JsonPropertyName("side")]
        public string Side { get; set; }

        [JsonPropertyName("quantity")]
        public decimal Quantity { get; set; }

        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("commission")]
        public decimal Commission { get; set; }

        [JsonPropertyName("execution_time")]
        public DateTime ExecutionTime { get; set; }
    }

    // Position update message
    public class LimePositionUpdateMessage : LimeWebSocketMessage
    {
        [JsonPropertyName("account_number")]
        public string AccountNumber { get; set; }

        [JsonPropertyName("symbol")]
        public string Symbol { get; set; }

        [JsonPropertyName("quantity")]
        public decimal Quantity { get; set; }

        [JsonPropertyName("average_price")]
        public decimal AveragePrice { get; set; }

        [JsonPropertyName("market_value")]
        public decimal MarketValue { get; set; }

        [JsonPropertyName("unrealized_pnl")]
        public decimal UnrealizedPnl { get; set; }
    }

    // Balance update message
    public class LimeBalanceUpdateMessage : LimeWebSocketMessage
    {
        [JsonPropertyName("account_number")]
        public string AccountNumber { get; set; }

        [JsonPropertyName("cash_balance")]
        public decimal CashBalance { get; set; }

        [JsonPropertyName("buying_power")]
        public decimal BuyingPower { get; set; }

        [JsonPropertyName("equity")]
        public decimal Equity { get; set; }

        [JsonPropertyName("margin_requirement")]
        public decimal MarginRequirement { get; set; }
    }

    // Account status message
    public class LimeAccountStatusMessage : LimeWebSocketMessage
    {
        [JsonPropertyName("account_number")]
        public string AccountNumber { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }
    }

    // Heartbeat message
    public class LimeHeartbeatMessage : LimeWebSocketMessage
    {
        [JsonPropertyName("server_time")]
        public DateTime ServerTime { get; set; }
    }

    // Subscribe request
    public class LimeSubscribeRequest
    {
        [JsonPropertyName("action")]
        public string Action { get; set; } = "subscribe";

        [JsonPropertyName("channel")]
        public string Channel { get; set; }

        [JsonPropertyName("account_number")]
        public string AccountNumber { get; set; }
    }

    // Authentication request
    public class LimeAuthRequest
    {
        [JsonPropertyName("action")]
        public string Action { get; set; } = "authenticate";

        [JsonPropertyName("token")]
        public string Token { get; set; }
    }

    // Generic response
    public class LimeWebSocketResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }
    }
}