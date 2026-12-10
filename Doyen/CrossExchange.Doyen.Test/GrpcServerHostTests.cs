using Doyen.gRPC;
using Doyen.gRPC.Algorithms;
using Grpc.Core;
using Grpc.Net.Client;

namespace CrossExchange.Doyen.Test
{
    [TestClass]
    public sealed class GrpcServerHostTests
    {
        private sealed class StubServer : AlgorithmServer.AlgorithmServerBase
        {
            public override Task<ListAvailableAlgorithmsResponse> ListAvailableAlgorithms(ListAvailableAlgorithmsRequest request, ServerCallContext context) =>
                Task.FromResult(new ListAvailableAlgorithmsResponse { Success = true, Reason = request.NameFilter });
        }

        [TestMethod]
        public async Task HostsServiceOverInsecureHttp2()
        {
            const int port = 47123;
            await using var host = await GrpcServerHost.StartAsync(new StubServer(), "localhost", port);
            using var channel = GrpcChannel.ForAddress($"http://localhost:{port}");
            var client = new AlgorithmServer.AlgorithmServerClient(channel);

            var response = await client.ListAvailableAlgorithmsAsync(new ListAvailableAlgorithmsRequest { NameFilter = "ping" });

            Assert.IsTrue(response.Success);
            Assert.AreEqual("ping", response.Reason);
        }
    }
}
