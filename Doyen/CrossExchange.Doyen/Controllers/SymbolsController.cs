using System;

namespace CrossExchange.Doyen.Controllers
{
    internal class SymbolsController
    {
        private static SymbolsController? _instance = new Lazy<SymbolsController>(() => new SymbolsController()).Value;
        internal static SymbolsController Instance => _instance ??= new SymbolsController();

        internal event SymbolsUpdate? SymbolsUpdateEvent;
        internal delegate void SymbolsUpdate();

        internal void NotifySymbolsUpdated()
        {
            SymbolsUpdateEvent?.Invoke();
        }
    }
}
