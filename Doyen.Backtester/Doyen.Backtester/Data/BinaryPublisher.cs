using System;
using System.Collections.Generic;
using System.Text;
using Doyen.Backtester.Models;

namespace Doyen.Backtester.Data
{
    internal class BinaryPublisher(
        string sourceAddress,
        int sourcePort,
        string publisherAddress,
        int publisherPort,
        string routerAddress,
        int routerPort
    ) { }
}
