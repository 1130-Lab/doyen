using System;
using CrossExchange.Doyen.Services;

namespace CrossExchange.Doyen.Controllers
{
    internal class HotkeysController
    {
        private static HotkeysController? _instance = new Lazy<HotkeysController>(() => new HotkeysController()).Value;
        internal static HotkeysController Instance => _instance ??= new HotkeysController();

        internal event HotkeysUpdate? HotkeysUpdateEvent;
        internal delegate void HotkeysUpdate();

        internal void NotifyHotkeysUpdated()
        {
            HotkeysUpdateEvent?.Invoke();
        }

        /// <summary>
        /// Gets the centralized hotkey service for direct access to registration/unregistration.
        /// </summary>
        internal HotkeyService HotkeyService => Services.HotkeyService.Instance;
    }
}
