/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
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
