using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Doyen.gRPC
{
    /// <summary>
    /// Hosts an existing gRPC service instance on an insecure HTTP/2 (h2c) Kestrel endpoint.
    /// Replaces the deprecated Grpc.Core <c>Server</c>; clients connect with <c>http://host:port</c>.
    /// </summary>
    public static class GrpcServerHost
    {
        public static async Task<WebApplication> StartAsync<TService>(TService service, string host, int port)
            where TService : class
        {
            var builder = WebApplication.CreateSlimBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.ConfigureKestrel(kestrel =>
            {
                void Http2(ListenOptions o) => o.Protocols = HttpProtocols.Http2;
                if (host is "localhost")
                    kestrel.ListenLocalhost(port, Http2);
                else if (host is "" or "*" or "0.0.0.0" or "[::]")
                    kestrel.ListenAnyIP(port, Http2);
                else
                    kestrel.Listen(IPAddress.Parse(host), port, Http2);
            });
            builder.Services.AddGrpc(o => o.MaxReceiveMessageSize = null);
            builder.Services.AddSingleton(service);

            var app = builder.Build();
            app.MapGrpcService<TService>();
            await app.StartAsync();
            return app;
        }
    }
}
