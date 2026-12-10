using CrossExchange.Doyen.Models;
using CrossExchange.Models.Enums;

namespace CrossExchange.Doyen.Scripting.Algorithms
{
    internal class DoyenAlgorithmOrder
    {
        internal required DoyenAlgorithm Algorithm { get; set; }
        internal required CEExchangeType Exchange { get; set; }
        internal required DoyenOrder Order { get; set; }
    }
}
