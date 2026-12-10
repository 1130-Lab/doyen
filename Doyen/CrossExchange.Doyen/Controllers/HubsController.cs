using System;
using System.Threading.Tasks;
using CrossExchange.Doyen.Interfaces;
using CrossExchange.WebAPI.Shared.Clients;
using CrossExchange.WebAPI.Shared.Models.Public;

namespace CrossExchange.Doyen.Controllers
{
    internal class HubsController
    {
        private static HubsController? _instance = new Lazy<HubsController>(() => new HubsController()).Value;
        internal static HubsController Instance =>
            _instance ?? throw new InvalidOperationException("HubsController instance is not initialized.");

        private INewsManager? _newsManager;
        internal NewsHubClient? NewsHubClient => _newsManager?.NewsHubClient;

        internal async Task ConnectHubs(string username, LoginResponse loginResponse)
        {
            if (loginResponse.Membership == null || loginResponse.Membership.Features == null)
            {
                return;
            }
            if (
                loginResponse.Membership.Features.Find(t => t.Id == 100) is Feature newsFeature
                && newsFeature.Key != null
            )
            {
                // Use feature flag to determine which news manager to use
#if !(FREE || DEBUG_FREE)
                _newsManager = new NewsManager();
#else
                _newsManager = new NullNewsManager();
#endif
                if(loginResponse.Token == null)
                {
                    throw new InvalidOperationException("Login response token is null.");
                }
                await _newsManager.ConnectAsync(username, loginResponse.Token);
            }
        }

        internal void Disconnect()
        {
            _newsManager?.Disconnect();
            _newsManager = null;
        }
    }
}
