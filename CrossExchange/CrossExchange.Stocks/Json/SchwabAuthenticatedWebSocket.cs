using System.Text.Json.Serialization;

namespace CrossExchange.Stocks.Json
{
    // --- Order Created/Accepted Events ---
    public class SchwabOrderCreatedEventMessage
    {
        public required string EventType { get; set; }
        public required SchwabOrderCreatedEvent Order { get; set; }
    }

    public class SchwabOrderAcceptedEventMessage
    {
        public required string EventType { get; set; }
        public required SchwabOrderAcceptedEvent OrderAcceptedEvent { get; set; }
    }

    public class SchwabOrderCreatedEventEquityOrder
    {
        public required string EventType { get; set; }
    }

    public class SchwabOrderCreatedEvent
    {
        public required string SchwabOrderID { get; set; }
        public required string AccountNumber { get; set; }
        public required SchwabOrderDetails Order { get; set; }
    }

    public class SchwabOrderAcceptedEvent
    {
        public required string EventType { get; set; }
        public required SchwabTimestamp CreatedTimeStamp { get; set; }
        public required SchwabTimestamp ExpiryTimeStamp { get; set; }
        public required string Status { get; set; }
        public required string TradingSessionCodeOnOrderEntry { get; set; }
        public required QuoteOnOrderEntry QuoteOnOrderEntry { get; set; }
    }

    // --- Cancel Event ---
    public class SchwabOrderCancelEvent
    {
        public required string SchwabOrderID { get; set; }
        public required string AccountNumber { get; set; }
        public required SchwabCancelBaseEvent BaseEvent { get; set; }
        public required string CancelRequestType { get; set; }
    }

    public class SchwabCancelBaseEvent
    {
        public required string EventType { get; set; }
        public required SchwabCancelAcceptedEvent CancelAcceptedEvent { get; set; }
    }

    public class SchwabCancelAcceptedEvent
    {
        public required string EventType { get; set; }
        public required string LifecycleSchwabOrderID { get; set; }
        public required SchwabTimestamp PlanSubmitDate { get; set; }
        public required string ClientProductCode { get; set; }
        public required bool AutoConfirm { get; set; }
        public required SchwabTimestamp CancelTimeStamp { get; set; }
        public required List<SchwabLegCancelRequestInfo> LegCancelRequestInfoList { get; set; }
        public required string LegStatus { get; set; }
        public required string LegSubStatus { get; set; }
        public required SchwabTimestamp CancelAcceptedTime { get; set; }
        public required string EventUserID { get; set; }
    }

    public class SchwabLegCancelRequestInfo
    {
        public required string LegID { get; set; }
        public required SchwabQuote IntendedOrderQuantity { get; set; }
        public required SchwabQuote RequestedAmount { get; set; }
    }

    // --- UROut Completed Events ---
    public class SchwabOrderUROutCompletedEvent
    {
        public required string SchwabOrderID { get; set; }
        public required string AccountNumber { get; set; }
        public required SchwabUROutBaseEvent BaseEvent { get; set; }
    }

    public class SchwabUROutBaseEvent
    {
        public required string EventType { get; set; }
        public required SchwabOrderUROutCompletedEventDetails OrderUROutCompletedEvent { get; set; }
    }

    public class SchwabOrderUROutCompletedEventDetails
    {
        public required string EventType { get; set; }
        public required string LegId { get; set; }
        public required string ExecutionId { get; set; }
        public SchwabQuote? LeavesQuantity { get; set; }
        public required SchwabQuote CancelQuantity { get; set; }
        public required string LegStatus { get; set; }
        public required string LegSubStatus { get; set; }
        public required string OutCancelType { get; set; }
        public required List<SchwabValidationDetail> ValidationDetail { get; set; }
    }

    public class SchwabValidationDetail
    {
        public required string SchwabOrderID { get; set; }
        public required string NgOMSRuleName { get; set; }
        public required string NgOMSRuleDescription { get; set; }
    }

    // --- UROut Completed Event V2 (with Venue/Execution timestamps) ---
    public class SchwabOrderUROutCompletedEventV2
    {
        public required string SchwabOrderID { get; set; }
        public required string AccountNumber { get; set; }
        public required SchwabUROutBaseEventV2 BaseEvent { get; set; }
    }

    public class SchwabUROutBaseEventV2
    {
        public required string EventType { get; set; }
        public required SchwabOrderUROutCompletedEventDetailsV2 OrderUROutCompletedEvent { get; set; }
    }

    public class SchwabOrderUROutCompletedEventDetailsV2
    {
        public required string EventType { get; set; }
        public required string LegId { get; set; }
        public required string ExecutionId { get; set; }
        public SchwabQuote? LeavesQuantity { get; set; }
        public required SchwabQuote CancelQuantity { get; set; }
        public required string LegStatus { get; set; }
        public required string LegSubStatus { get; set; }
        public required string OutCancelType { get; set; }
        public required SchwabTimestamp VenueExecutionTimeStamp { get; set; }
        public required SchwabTimestamp ExecutionTimeStamp { get; set; }
        public required string RouteName { get; set; }
    }

    // --- Execution Request Completed Event ---
    public class SchwabExecutionRequestCompletedEvent
    {
        public required string SchwabOrderID { get; set; }
        public required string AccountNumber { get; set; }
        public required SchwabExecutionRequestBaseEvent BaseEvent { get; set; }
    }

    public class SchwabExecutionRequestBaseEvent
    {
        public required string EventType { get; set; }
        public required SchwabExecutionRequestCompletedEventDetails ExecutionRequestCompletedEvent { get; set; }
    }

    public class SchwabExecutionRequestCompletedEventDetails
    {
        public required string EventType { get; set; }
        public required string LegId { get; set; }
        public required string ResponseType { get; set; }
        public required SchwabTimestamp ExecutionTime { get; set; }
        public required int RouteSequenceNumber { get; set; }
        public required string RouteStatus { get; set; }
        public required SchwabTimestamp RouteAcknowledgmentTimeStamp { get; set; }
        public required string ClientOrderID { get; set; }
    }

    // --- Execution Created Event ---
    public class SchwabExecutionCreatedEvent
    {
        public required string SchwabOrderID { get; set; }
        public required string AccountNumber { get; set; }
        public required SchwabExecutionCreatedBaseEvent BaseEvent { get; set; }
    }

    public class SchwabExecutionCreatedBaseEvent
    {
        public required string EventType { get; set; }
        public required SchwabExecutionCreatedEventExecutionInfo ExecutionCreatedEventExecutionInfo { get; set; }
    }

    public class SchwabExecutionCreatedEventExecutionInfo
    {
        public required string EventType { get; set; }
        public required string LegId { get; set; }
        public required SchwabExecutionInfo ExecutionInfo { get; set; }
        public required SchwabTimestamp AsOfTimeStamp { get; set; }
        public required int RouteSequenceNumber { get; set; }
    }

    public class SchwabExecutionInfo
    {
        public required int ExecutionSequenceNumber { get; set; }
        public required string ExecutionId { get; set; }
        public required SchwabQuote ExecutionQuantity { get; set; }
        public required SchwabTimestamp ExecutionTimeStamp { get; set; }
        public required string ExecutionTransType { get; set; }
        public required string ExecutionCapacityCode { get; set; }
        public required string RouteName { get; set; }
        public required int RouteSequenceNumber { get; set; }
        public required SchwabTimestamp VenuExecutionTimeStamp { get; set; }
        public required string CancelType { get; set; }
        public required string ReportingCapacityCode { get; set; }
        public SchwabTimestamp? AsOfTimeStamp { get; set; }
        public required string ClientOrderID { get; set; }
    }

    // --- Order Details and Supporting Types ---
    public class SchwabOrderDetails
    {
        public required SchwabAccountInfo AccountInfo { get; set; }
        public required SchwabClientChannelInfo ClientChannelInfo { get; set; }
        public required SchwabTimestamp LifecycleCreatedTimestamp { get; set; }
        public required string LifecycleSchwabOrderID { get; set; }
        public required SchwabTimestamp EntryTimestamp { get; set; }
        public required SchwabTimestamp ExpiryTimeStamp { get; set; }
        public required bool AutoConfirm { get; set; }
        public required SchwabTimestamp PlanSubmitDate { get; set; }
        public required string SourceOMS { get; set; }
        public required string FirmID { get; set; }
        public required string OrderAccount { get; set; }
        public required SchwabAssetOrderEquityOrderLeg AssetOrderEquityOrderLeg { get; set; }
    }

    public class SchwabAccountInfo
    {
        public required string AccountNumber { get; set; }
        public required string AccountBranch { get; set; }
        public required string CustomerOrFirmCode { get; set; }
        public required string OrderPlacementCustomerID { get; set; }
        public required string AccountState { get; set; }
        public required string AccountTypeCode { get; set; }
    }

    public class SchwabClientChannelInfo
    {
        public required string ClientProductCode { get; set; }
        public required string EventUserID { get; set; }
        public required string EventUserType { get; set; }
    }

    public class SchwabAssetOrderEquityOrderLeg
    {
        public required SchwabOrderInstruction OrderInstruction { get; set; }
        public required SchwabCommissionInfo CommissionInfo { get; set; }
        public required string AssetType { get; set; }
        public required string TimeInForce { get; set; }
        public required string OrderTypeCode { get; set; }
        public required List<SchwabOrderLeg> OrderLegs { get; set; }
        public required string OrderCapacityCode { get; set; }
        public required string SettlementType { get; set; }
        public required int Rule80ACode { get; set; }
        public required string SolicitedCode { get; set; }
        public required string TradeTag { get; set; }
        public required SchwabEquityOrder EquityOrder { get; set; }
    }

    public class SchwabOrderInstruction
    {
        public required string HandlingInstructionCode { get; set; }
        public required SchwabExecutionStrategy ExecutionStrategy { get; set; }
        public required SchwabPreferredRoute PreferredRoute { get; set; }
        public required SchwabEquityOrderInstruction EquityOrderInstruction { get; set; }
    }

    public class SchwabExecutionStrategy
    {
        public required string Type { get; set; }
        public required SchwabStopExecutionStrategy StopExecutionStrategy { get; set; }
    }

    public class SchwabStopExecutionStrategy
    {
        public required string Type { get; set; }
        public required SchwabQuote StopPrice { get; set; }
    }

    public class SchwabPreferredRoute { }
    public class SchwabEquityOrderInstruction { }

    public class SchwabCommissionInfo
    {
        public required SchwabQuote EstimatedOrderQuantity { get; set; }
        public required SchwabQuote EstimatedPrincipalAmount { get; set; }
        public required SchwabQuote EstimatedCommissionAmount { get; set; }
    }

    public class SchwabOrderLeg
    {
        public required string LegID { get; set; }
        public required string LegParentSchwabOrderID { get; set; }
        public required SchwabQuote Quantity { get; set; }
        public required string QuantityUnitCodeType { get; set; }
        public required SchwabQuote LeavesQuantity { get; set; }
        public required string BuySellCode { get; set; }
        public required SchwabSecurity Security { get; set; }
        public required SchwabQuoteOnOrderAcceptance QuoteOnOrderAcceptance { get; set; }
        public required SchwabLegClientRequestInfo LegClientRequestInfo { get; set; }
        public required string AccountingRuleCode { get; set; }
        public required SchwabQuote EstimatedNetAmount { get; set; }
        public required SchwabQuote EstimatedPrincipalAmnt { get; set; }
        public required SchwabEquityOrderLeg EquityOrderLeg { get; set; }
    }

    public class SchwabSecurity
    {
        public required string SchwabSecurityID { get; set; }
        public required string Symbol { get; set; }
        public required string UnderlyingSymbol { get; set; }
        public required string PrimaryExchangeCode { get; set; }
        public required string MajorAssetType { get; set; }
        public required string PrimaryMarketSymbol { get; set; }
        public required string ShortDescriptionText { get; set; }
        public required string ShortName { get; set; }
        public required string CUSIP { get; set; }
        public required string SEDOL { get; set; }
        public required string ISIN { get; set; }
    }

    public class SchwabQuoteOnOrderAcceptance
    {
        public required SchwabQuote Ask { get; set; }
        public required SchwabQuoteSize AskSize { get; set; }
        public required SchwabQuote Bid { get; set; }
        public required SchwabQuoteSize BidSize { get; set; }
        public required SchwabTimestamp QuoteTimestamp { get; set; }
        public required string Symbol { get; set; }
        public required string QuoteTypeCode { get; set; }
        public required SchwabQuote Mid { get; set; }
        public required string SchwabOrderID { get; set; }
    }

    public class SchwabLegClientRequestInfo
    {
        public required string SecurityId { get; set; }
        public required string SecurityIdTypeCd { get; set; }
    }

    public class SchwabEquityOrderLeg { }
    public class SchwabEquityOrder { }

    // --- Quote/Time/Size Types ---
    public class QuoteOnOrderEntry
    {
        public required string Symbol { get; set; }
        public required string SchwabOrderID { get; set; }
        public required SchwabQuote Ask { get; set; }
        public required SchwabQuoteSize AskSize { get; set; }
        public required SchwabQuote Bid { get; set; }
        public required SchwabQuoteSize BidSize { get; set; }
        public required SchwabTimestamp QuoteTimestamp { get; set; }
        public required string QuoteTypeCode { get; set; }
        public required SchwabQuote Mid { get; set; }
    }

    public class SchwabTimestamp
    {
        public required string DateTimeString { get; set; }

        [JsonIgnore]
        public DateTime DateTime => System.DateTime.Parse(DateTimeString);
    }

    public class SchwabQuote
    {
        public required string lo { get; set; }
        public int SignScale { get; set; }
    }

    public class SchwabQuoteSize
    {
        public required string lo { get; set; }
    }
}
