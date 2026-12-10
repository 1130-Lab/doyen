using System;
using System.Collections.Generic;
using System.Text;

namespace Doyen.Backtester.Models
{
    public enum MessageFormat
    {
        None = 0,
        gRPC = 1,
        Binary = 2,
    }

    public class DataFormatter(string script, MessageFormat format) { }
}
