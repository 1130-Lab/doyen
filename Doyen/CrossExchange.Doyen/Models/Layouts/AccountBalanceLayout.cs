using System.Text.Json;

namespace CrossExchange.Doyen.Models.Layouts
{
    internal class AccountBalanceLayout : BaseGridFilterLayout
    {
        public AccountBalanceLayout()
        {
            Name = nameof(AccountBalanceLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}
