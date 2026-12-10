using System;
using System.Collections.Generic;
using System.Text;

namespace Doyen.Backtester.Data
{
    // Routes data from the source to the host and cluster using gRPC protocol.
    internal class GrpcPublisher(
        string sourceAddress,
        int sourcePort,
        string hostAddress,
        int hostPort,
        string clusterAddress,
        int clusterPort
    ) { }
}
