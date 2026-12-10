using System.Threading.Tasks;

namespace CrossExchange.Test.Profiler
{
    internal class Program
    {
        static void Main(string[] args)
        {
            WebsocketPublicTests tests = new WebsocketPublicTests();
            tests.OrderBookStressTest(3).Wait();
        }
    }
}
