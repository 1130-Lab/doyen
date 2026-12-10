using System.Text.Json;

namespace CrossExchange.Doyen.Models.Layouts
{
    public class AccountActivityTrayLayout : DoyenLayout
    {
        public double TrayBounds { get; set; }

        public string? SerializedDock { get; set; }

        public OpenOrdersLayout? OpenOrdersLayout { get; set; }
        
        public OrderHistoryLayout? OrderHistoryLayout { get; set; }

        public TradeHistoryLayout? TradeHistoryLayout { get; set; }

        public AccountActivityTrayLayout()
        {
            Name = nameof(AccountActivityTrayLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class OpenOrdersLayout : BaseGridFilterLayout
    {
        public OpenOrdersLayout()
        {
            Name = nameof(OpenOrdersLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class OrderHistoryLayout : BaseGridFilterLayout
    {
        public OrderHistoryLayout()
        {
            Name = nameof(OrderHistoryLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class TradeHistoryLayout : BaseGridFilterLayout
    {
        public TradeHistoryLayout()
        {
            Name = nameof(TradeHistoryLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}
