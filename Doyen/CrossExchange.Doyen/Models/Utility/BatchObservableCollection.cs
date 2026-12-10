/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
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
