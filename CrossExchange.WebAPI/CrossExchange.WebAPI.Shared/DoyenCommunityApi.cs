using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CrossExchange.WebAPI.Shared.Models.Public;
using CrossExchange.WebAPI.Shared.Models.Shared;

namespace CrossExchange.WebAPI.Shared
{
    public class DoyenCommunityApi
    {
        private readonly HttpClient _http;
        private readonly string _baseUrl;
        private readonly string _apiContext;
        public string? AuthToken { get; private set; }

        public DoyenCommunityApi(string baseUrl, string version = "v1")
        {
            _baseUrl = baseUrl;
            _apiContext = $"api/{version}";
            _http = new HttpClient();
            _http.BaseAddress = new Uri(_baseUrl);
            _http.DefaultRequestHeaders.Accept.Clear();
            _http.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json")
            );
        }

        public async Task<LoginResponse?> LoginAsync(string username, string password)
        {
            LoginRequest loginRequest = new LoginRequest()
            {
                Username = username,
                Password = password,
                Origin = "Desktop",
            };
            HttpResponseMessage response = await _http.PostAsJsonAsync(
                $"{_apiContext}/Users/Login",
                loginRequest
            );
            if (!response.IsSuccessStatusCode)
                return new LoginResponse()
                {
                    Message = $"{response.StatusCode}: {response.RequestMessage}",
                };
            LoginResponse loginResponse =
                await response.Content.ReadFromJsonAsync<LoginResponse>()
                ?? throw new InvalidDataException("Invalid user data json");
            if (loginResponse != null && loginResponse.Token != null)
            {
                AuthToken = loginResponse.Token;
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                    "Bearer",
                    AuthToken
                );
            }
            return loginResponse;
        }

        // Application endpoints
        public async Task<ApplicationVersion> GetVersionInfoAsync(ApplicationVersion version)
        {
            var response = await _http.PostAsJsonAsync(
                $"{_apiContext}/Application/version",
                version
            );
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidDataException("Failed to retrieve application information.");
            }
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<ApplicationVersion>(json)
                ?? throw new DataMisalignedException(
                    "Failed to deserialize application version information."
                );
        }

        public async Task<List<ApplicationVersion>> GetMyDownloadsAsync()
        {
            var response = await _http.GetFromJsonAsync<List<ApplicationVersion>>(
                $"{_apiContext}/Application/my-downloads"
            );
            return response ?? new List<ApplicationVersion>();
        }

        public async Task<DownloadLink> GetDownloadLink(ApplicationVersion version)
        {
            var response = await _http.PostAsJsonAsync(
                $"{_apiContext}/Application/download",
                version
            );
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidDataException("Failed to retrieve download link.");
            }
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<DownloadLink>(json)
                ?? throw new DataMisalignedException("Failed to deserialize download link.");
        }

        // Get the modules for a specific application
        public async Task<List<EncryptedModule>> GetModulesAsync(ApplicationModulesRequest request)
        {
            var response = await _http.PostAsJsonAsync(
                $"{_apiContext}/Application/get-modules",
                request
            );
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidDataException("Failed to retrieve application modules.");
            }
            string json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<EncryptedModule>>(json)
                ?? new List<EncryptedModule>();
        }

        // User info
        public async Task<Profile> GetMyProfileAsync()
        {
            var response = await _http.GetAsync($"{_apiContext}/Users/profile");
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidDataException("Failed to retrieve user profile.");
            }
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<Profile>(json)
                ?? throw new DataMisalignedException("Failed to deserialize user profile.");
        }

        public async Task<CustomerService> GetCustomerServiceAsync()
        {
            var response = await _http.GetAsync($"{_apiContext}/Users/customer-service");
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidDataException("Failed to retrieve customer service information.");
            }
            try
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<CustomerService>(json)
                    ?? throw new DataMisalignedException(
                        "Failed to deserialize customer service information."
                    );
            }
            catch (JsonException)
            {
                return new CustomerService()
                {
                    ServiceName = "Doyen Support (off-hours)",
                    Description =
                        "The office is currently closed. Please leave us an email and we will respond once we're open.",
                    ContactEmail = "support@doyentrading.com",
                    ContactPhone = "Not available at this time.",
                    DaysOfWeek = new int[] { 0, 1, 2, 3, 4, 5, 6 },
                };
            }
        }

        // UsageData endpoints
        public async Task<SymbolSelection?> AddSymbolSelectionAsync(string symbol)
        {
            var request = new SymbolSelectionRequest { Symbol = symbol };
            var response = await _http.PostAsJsonAsync($"{_apiContext}/UsageData/symbols", request);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<SymbolSelection>(json);
        }

        public async Task<SymbolSelection?> AddSymbolSelectionAsync(SymbolSelectionRequest request)
        {
            var response = await _http.PostAsJsonAsync($"{_apiContext}/UsageData/symbols", request);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<SymbolSelection>(json);
        }

        public async Task<ChartAction?> AddChartActionAsync(
            string symbol,
            string exchange,
            string timeframe
        )
        {
            var request = new ChartActionRequest
            {
                Symbol = symbol,
                Exchange = exchange,
                Timeframe = timeframe,
            };
            var response = await _http.PostAsJsonAsync($"{_apiContext}/UsageData/charts", request);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<ChartAction>(json);
        }

        public async Task<ChartAction?> AddChartActionAsync(ChartActionRequest request)
        {
            var response = await _http.PostAsJsonAsync($"{_apiContext}/UsageData/charts", request);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<ChartAction>(json);
        }

        public async Task<OrderBookAction?> AddOrderBookActionAsync(OrderBookActionRequest request)
        {
            var response = await _http.PostAsJsonAsync(
                $"{_apiContext}/UsageData/orderbooks",
                request
            );
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<OrderBookAction>(json);
        }

        public async Task<OrderSent?> AddOrderSentAsync(OrderSentRequest request)
        {
            var response = await _http.PostAsJsonAsync(
                $"{_apiContext}/UsageData/orders/sent",
                request
            );
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<OrderSent>(json);
        }

        public async Task<OrderCancel?> AddOrderCancelAsync(OrderCancelRequest request)
        {
            var response = await _http.PostAsJsonAsync(
                $"{_apiContext}/UsageData/orders/cancel",
                request
            );
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<OrderCancel>(json);
        }

        public async Task<UserSession?> StartUserSessionAsync()
        {
            var response = await _http.PostAsync($"{_apiContext}/UsageData/sessions/start", null);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<UserSession>(json);
        }

        public async Task<UserSession?> EndUserSessionAsync(SessionEndRequest request)
        {
            var response = await _http.PostAsJsonAsync(
                $"{_apiContext}/UsageData/sessions/end",
                request
            );
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<UserSession>(json);
        }

        public async Task<UserSession?> EndUserSessionAsync(string sessionId)
        {
            var request = new SessionEndRequest { SessionId = sessionId };
            return await EndUserSessionAsync(request);
        }
    }
}
