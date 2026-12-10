using NLog.Filters;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Models
{
    internal interface IHighFrequencyRenderable<I, T> 
        where I : notnull
        where T : class
    {
        Task RenderOnIntervalTask(CancellationToken cancelToken);

        ConcurrentDictionary<I, T> DataTable { get; }
        ConcurrentDictionary<T, bool> DataTableHasUpdatesTable { get; }
        bool IsRealtime { get; }
        int RenderFrequency { get; }

        void Render(T update);
    }
}
