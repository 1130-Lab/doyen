using Microsoft.Extensions.Configuration;

namespace CrossExchange.Models
{
    public class CEConfiguration
    {
        private readonly IConfiguration _configuration;

        public CEConfiguration(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public List<CEExchange> Exchanges => _configuration.GetSection("Application:Exchanges").Get<List<CEExchange>>()!;

        public void Merge(CEConfiguration otherConfiguration)
        {
            foreach (CEExchange? exchange in otherConfiguration.Exchanges)
            {
                var existingExchange = Exchanges.Find(e => e.Name == exchange.Name);
                if (existingExchange == null)
                {
                    Exchanges.Add(exchange);
                }
                else
                {
                    existingExchange.Merge(exchange);
                }
            }
        }
    }
}
