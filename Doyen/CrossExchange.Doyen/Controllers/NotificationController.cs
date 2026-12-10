/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using SukiUI.Toasts;
using System;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Controllers
{
    internal class NotificationController
    {
        private static NotificationController _instance = new Lazy<NotificationController>().Value;
        internal static NotificationController Instance => _instance;

        internal void ShowToast_NoDependency(string title, string message, Avalonia.Controls.Notifications.NotificationType type)
        {
            if (Avalonia.Threading.Dispatcher.UIThread.CheckAccess() == false)
            {
                Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
                {
                    ShowToast_NoDependency(title, message, type);
                });
            }
            else
            {
                var toast = AppController.Instance.ToastManager.CreateToast()
                    .WithTitle(title)
                    .WithContent(message);
                toast.SetCanDismissByClicking(true);
                toast.SetType(type);

                switch (type)
                {
                    case Avalonia.Controls.Notifications.NotificationType.Error:
                        break;
                    case Avalonia.Controls.Notifications.NotificationType.Success:
                        toast.SetDismissAfter(TimeSpan.FromSeconds(5));
                        break;
                    default:
                        toast.SetDismissAfter(TimeSpan.FromSeconds(5));
                        break;
                }

                toast.Queue();
            }
        }

        internal void Show(string title, string message, Avalonia.Controls.Notifications.NotificationType type, SymbolSettings? symbol = null, bool playSound = true)
        {
            Task.Factory.StartNew(() => {
                ShowToast(title, message, type, symbol, playSound);
            });
        }

        internal void ShowToast(string title, string message, Avalonia.Controls.Notifications.NotificationType type, SymbolSettings? symbol = null, bool playSound = true)
        {
            if (Avalonia.Threading.Dispatcher.UIThread.CheckAccess() == false)
            {
                Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
                {
                    ShowToast(title, message, type, symbol, playSound);
                });
            }
            else
            {
                if (playSound)
                {
                    PlaySound(type, symbol);
                }
                var toast = AppController.Instance.ToastManager.CreateToast()
                    .WithTitle(title)
                    .WithContent(message);
                toast.SetCanDismissByClicking(true);
                toast.SetType(type);

                switch (type)
                {
                    case Avalonia.Controls.Notifications.NotificationType.Error:
                        break;
                    case Avalonia.Controls.Notifications.NotificationType.Success:
                        if (symbol == null)
                        {
                            toast.SetDismissAfter(TimeSpan.FromSeconds(5));
                        }
                        break;
                    default:
                        toast.SetDismissAfter(TimeSpan.FromSeconds(5));
                        break;
                }

                toast.Queue();
            }
        }


        private static void PlaySound(Avalonia.Controls.Notifications.NotificationType type, SymbolSettings? symbol = null)
        {
            if (symbol == null)
            {
                switch (type)
                {
                    case Avalonia.Controls.Notifications.NotificationType.Error:
                        if (ConfigurationController.Instance.AppConfiguration.ErrorSoundEnabled)
                        {
                            AudioController.Instance.Play("Error");
                        }
                        break;
                    case Avalonia.Controls.Notifications.NotificationType.Warning:
                        if (ConfigurationController.Instance.AppConfiguration.WarningSoundEnabled)
                        {
                            AudioController.Instance.Play("Warning");
                        }
                        break;
                    case Avalonia.Controls.Notifications.NotificationType.Success:
                        if (ConfigurationController.Instance.AppConfiguration.MessageSoundEnabled)
                        {
                            AudioController.Instance.Play("Message");
                        }
                        break;
                }
            }
            else
            {
                if (symbol.AlertSound != null && symbol.AlertSound != "None")
                {
                    AudioController.Instance.Play(symbol.AlertSound);
                }
            }
        }
    }
}
