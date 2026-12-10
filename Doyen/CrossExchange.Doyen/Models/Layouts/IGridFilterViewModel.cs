using System;
using SequelFilter;

namespace CrossExchange.Doyen.Models.Layouts
{
    internal interface IGridFilterViewModel
    {
        Action<string>? OnExceptionThrown { get; set; }
        GridFilter GridFilter { get; set; }
        ExecutableExpression? GridFilterExpression { get; set; }
        string? GridFilterString { get; set; }

        void UpdateGridFilter(GridFilter newFilter);

        void ApplyGridFilter();
    }
}
