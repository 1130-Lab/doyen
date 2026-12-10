using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace CrossExchange.Doyen.Models
{
    internal class BatchObservableCollection<T> : ObservableCollection<T>
    {
        private bool _suppressNotification = false;
        private bool _hasChanges = false;

        public void SuspendNotifications()
        {
            _suppressNotification = true;
            _hasChanges = false;
        }

        public void ResumeNotifications()
        {
            _suppressNotification = false;
            if (_hasChanges)
            {
                // Signal a reset to refresh all items at once
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            }
        }

        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            if (_suppressNotification)
            {
                _hasChanges = true;
            }
            else
            {
                base.OnCollectionChanged(e);
            }
        }
    }
}
