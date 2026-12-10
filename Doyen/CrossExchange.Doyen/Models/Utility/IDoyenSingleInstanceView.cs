using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace CrossExchange.Doyen.Models
{
    public interface IDoyenSingleInstanceView
    {
        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }

        public string? InstanceKey { get; }

        public bool RequireGetKey { get; }

        public abstract string GetKey(ObservableObject viewModel);
    }
}
