/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CrossExchange.Doyen.Controllers;

namespace CrossExchange.Doyen.Views
{
    public partial class DoyenLinkButton : UserControl
    {
        public static readonly StyledProperty<string> LinkTextProperty = AvaloniaProperty.Register<
            DoyenLinkButton,
            string
        >(nameof(LinkText), "Doyen Trading");

        public static readonly StyledProperty<string> LinkUrlProperty = AvaloniaProperty.Register<
            DoyenLinkButton,
            string
        >(nameof(LinkUrl), "https://doyentrading.com");

        public static readonly StyledProperty<FontWeight> LinkFontWeightProperty = AvaloniaProperty.Register<
            DoyenLinkButton,
            FontWeight
        >(nameof(LinkFontWeight), FontWeight.Regular);

        public string LinkText
        {
            get => GetValue(LinkTextProperty);
            set => SetValue(LinkTextProperty, value);
        }

        public string LinkUrl
        {
            get => GetValue(LinkUrlProperty);
            set => SetValue(LinkUrlProperty, value);
        }

        public FontWeight LinkFontWeight
        {
            get => GetValue(LinkFontWeightProperty);
            set => SetValue(LinkFontWeightProperty, value);
        }

        public DoyenLinkButton()
        {
            InitializeComponent();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == LinkTextProperty)
                txt_LinkText.Text = LinkText;
            else if (change.Property == LinkFontWeightProperty)
                txt_LinkText.FontWeight = LinkFontWeight;
        }

        private void Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            OpenDoyenLink();
            e.Handled = true; // Prevent further propagation of the event
        }

        private void OpenDoyenLink()
        {
                OpenLinkExternal();
            LinkFontWeight = FontWeight.Bold;
        }

        private void OpenLinkExternal()
        {
            try
            {
                // Cross-platform implementation to open URLs in the default browser
                var url = LinkUrl;

                if (OperatingSystem.IsWindows())
                {
                    System.Diagnostics.Process.Start(
                        new System.Diagnostics.ProcessStartInfo { FileName = url, UseShellExecute = true }
                    );
                }
                else if (OperatingSystem.IsMacOS())
                {
                    System.Diagnostics.Process.Start("open", url);
                }
                else if (OperatingSystem.IsLinux())
                {
                    System.Diagnostics.Process.Start("xdg-open", url);
                }
                else
                {
                    // Fallback for other platforms
                    System.Diagnostics.Process.Start(
                        new System.Diagnostics.ProcessStartInfo { FileName = url, UseShellExecute = true }
                    );
                }
            }
            catch (Exception ex)
            {
                // Log or handle any exceptions that might occur when trying to open the URL
                System.Diagnostics.Debug.WriteLine($"Error opening URL: {ex.Message}");
            }
        }
    }
}
