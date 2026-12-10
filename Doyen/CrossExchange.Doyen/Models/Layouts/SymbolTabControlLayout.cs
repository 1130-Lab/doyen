using System.Collections.Generic;
using System.Text.Json;

namespace CrossExchange.Doyen.Models.Layouts
{
    public class SymbolTabControlLayout : DoyenLayout
    {
        public List<SymbolTraderLayout>? SymbolTraderLayouts { get; set; }

        public SymbolTabControlLayout()
        {
            Name = nameof(SymbolTabControlLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}
