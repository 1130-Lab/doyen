using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;

namespace CrossExchange.Crypto.Exchange
{
    public class HodlHodlClient : ICrossExchangeClient
    {
        public CEExchange Configuration { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

        public CEExchangeType Exchange => throw new NotImplementedException();

        public bool OrderIdIsClientOrderId { get; protected set; } = false;
    }
}
