using System.Text.Json;
using CrossExchange.Models.Enums;

namespace CrossExchange.Models
{
    public class CEOrder
    {
        public DateTime TimeStamp { get; set; }
        public string? OrderId { get; set; }
        public string? ClientOrderId { get; set; }
        public string? Symbol { get; set; }
        public decimal Price { get; set; }
        public decimal Size { get; set; }
        public decimal FillPrice { get; set; }
        public decimal SizeFilled { get; set; }
        public CEExchangeType Exchange { get; set; }
        public DateTime? CompleteTimeStamp { get; set; }
        public CEOrderSide Side { get; set; }
        public CEOrderType Type { get; set; }
        public CEOrderStatus Status { get; set; }

        public bool IsInTerminalStatus => Status == CEOrderStatus.Unknown || Status == CEOrderStatus.Cancelled || Status == CEOrderStatus.Rejected || Status == CEOrderStatus.Filled;

        public void Update(CEOrder order)
        {
            if (order == null)
            {
                return;
            }
            if (order.Price != 0)
            {
                Price = order.Price;
            }
            if (order.Size != 0)
            {
                Size = order.Size;
            }
            if (order.SizeFilled != 0)
            {
                SizeFilled = order.SizeFilled;
            }
            if (order.Status != CEOrderStatus.Unknown)
            {
                Status = order.Status;
            }
        }

        public CEOrderStatus GetStatusFromString(CEExchangeType exchange, string statusString)
        {
            switch(exchange)
            {
                case CEExchangeType.Kraken:
                    switch(statusString)
                    {
                        case "pending":
                        case "pending_new":
                            return CEOrderStatus.Opening;
                        case "new":
                        case "open":
                        case "iceberg_refill":
                        case "restated":
                        case "status":
                            return CEOrderStatus.Open;
                        case "trade":
                        case "partially_filled":
                            return CEOrderStatus.PartiallyFilled;
                        case "amended":
                            return CEOrderStatus.Amended;
                        case "filled":
                        case "closed":
                            return CEOrderStatus.Filled;
                        case "canceled":
                            return CEOrderStatus.Cancelled;
                        case "expired":
                            return CEOrderStatus.Expired;
                        default:
                            return CEOrderStatus.Unknown;
                    }
                case CEExchangeType.BinanceUS:
                    switch(statusString)
                    {
                        case "NEW":
                            return CEOrderStatus.Open;
                        case "TRADE":
                            if(SizeFilled >= Size - 0.00001m)
                            {
                                return CEOrderStatus.Filled;
                            }
                            if(SizeFilled >= 0.00001m)
                            {
                                return CEOrderStatus.PartiallyFilled;
                            }
                            return CEOrderStatus.Open;
                        case "CANCELED":
                            return CEOrderStatus.Cancelled;
                        case "REJECTED":
                            return CEOrderStatus.Rejected;
                        case "EXPIRED":
                            return CEOrderStatus.Expired;
                        default:
                            return CEOrderStatus.Unknown;
                    }
                case CEExchangeType.CryptoCom:
                    switch(statusString)
                    {
                        case "PENDING":
                            return CEOrderStatus.Opening;
                        case "NEW":
                            return CEOrderStatus.Open;
                        case "REJECTED":
                            return CEOrderStatus.Rejected;
                        case "ACTIVE":
                            return CEOrderStatus.Open;
                        case "CANCELED":
                            return CEOrderStatus.Cancelled;
                        case "FILLED":
                            if (SizeFilled >= Size - 0.00001m)
                            {
                                return CEOrderStatus.Filled;
                            }
                            if (SizeFilled >= 0.00001m)
                            {
                                return CEOrderStatus.PartiallyFilled;
                            }
                            return CEOrderStatus.Open;
                        case "EXPIRED":
                            return CEOrderStatus.Expired;
                        default:
                            return CEOrderStatus.Unknown;
                    }
                case CEExchangeType.Coinbase:
                    switch(statusString)
                    {
                        case "PENDING":
                            return CEOrderStatus.Opening;
                        case "OPEN":
                            if(SizeFilled > 0.00001m)
                            {
                                return CEOrderStatus.PartiallyFilled;
                            }
                            return CEOrderStatus.Open;
                        case "FILLED":
                            return CEOrderStatus.Filled;
                        case "CANCEL_QUEUED":
                            return CEOrderStatus.Cancelling;
                        case "CANCELLED":
                            return CEOrderStatus.Cancelled;
                        case "EXPIRED":
                            return CEOrderStatus.Expired;
                        case "FAILED":
                            return CEOrderStatus.Rejected;
                        default:
                            return CEOrderStatus.Unknown;
                    }
                case CEExchangeType.Gemini:
                    switch(statusString)
                    {
                        case "fill":
                            if (SizeFilled >= Size)
                            {
                                return CEOrderStatus.Filled;
                            }
                            else
                            {
                                return CEOrderStatus.PartiallyFilled;
                            }
                        case "booked":
                            return CEOrderStatus.Open;
                        case "cancel_rejected":
                        case "rejected":
                            return CEOrderStatus.Rejected;
                        case "cancelled":
                            return CEOrderStatus.Cancelled;
                        case "accepted":
                            return CEOrderStatus.Open;
                        case "closed":
                            return CEOrderStatus.Filled;
                        default:
                            return CEOrderStatus.Unknown;
                    }
                default:
                    throw new NotImplementedException();
            }
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, Utility.CEJson.SerializerOptions);
        }
    }
}
