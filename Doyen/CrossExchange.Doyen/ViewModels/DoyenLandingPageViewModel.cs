/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.WebAPI.Shared.Models.Shared;
using Serilog;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class DoyenLandingPageViewModel : FontScalableViewModel, IDoyenSingleInstanceView
    {
        [ObservableProperty]
        private string _appName = "CrossExchange Doyen";

        [ObservableProperty]
        private string _appVersion = "1.0.0";

        [ObservableProperty]
        private string _releaseDate = DateTime.UtcNow.ToString("yyyy-MM-dd");

        [ObservableProperty]
        private string _releaseNotes = "### Release Notes Markdown";

        [ObservableProperty]
        private string _supportName = "Doyen Support";

        [ObservableProperty]
        private string _supportDescription = "Doyen support team.";

        [ObservableProperty]
        private bool _supportAvailable = false;

        [ObservableProperty]
        private string _supportEmail = "support@doyentrading.com";

        [ObservableProperty]
        private string _supportPhone = "Not available.";

        internal string DepthOfBookGuidePage =>
            ConfigurationController.Instance.RoutesConfiguration.Manual + "#depth-of-book";

        internal string FiltersGuidePage => ConfigurationController.Instance.RoutesConfiguration.Manual + "#filters";

        internal string ChartsGuidePage => ConfigurationController.Instance.RoutesConfiguration.Manual + "#charts";

        internal string AlgorithmsGuidePage =>
            ConfigurationController.Instance.RoutesConfiguration.Manual + "#algorithms";

        internal string NewsFeedGuidePage => ConfigurationController.Instance.RoutesConfiguration.Manual + "#news-feed";

        [ObservableProperty]
        private List<DoyenSupportScheduleItem> _supportSchedule = new List<DoyenSupportScheduleItem>();

        private int _startHourUtc = 9; // Default start hour in UTC
        private int _endHourUtc = 17; // Default end hour in UTC
        private int[] _daysOfWeek = new int[] { 1, 2, 3, 4, 5 }; // Default to Monday to Friday

        public string? InstanceKey => "LandingPage";
        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }

        internal DoyenLandingPageViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
                return;

            _ = Task.Run(async () =>
            {
                try
                {
                    await Initialize();
                }
                catch (Exception ex)
                {
                    Log.ForContext<DoyenLandingPageViewModel>()
                        .Error(ex, "Failed to initialize landing page data");
                }
            });
        }

        // Hack to get support whenever this page is loaded.
        public bool RequireGetKey { get; } = true;

        public string GetKey(ObservableObject viewModel)
        {
            GetIsSupportAvailable();
            return InstanceKey!;
        }

        internal async Task Initialize()
        {
            // All API calls are fine on a background thread.
            // Property sets must be dispatched to the UI thread.
            var userInfo = await AppController.Instance.CommunityApi.GetMyProfileAsync();
            if (userInfo == null)
            {
                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                {
                    AppName = "Doyen";
                    AppVersion = "Unknown";
                    ReleaseNotes = "No patch notes available.";
                });
            }

            var myCustomerService = await AppController.Instance.CommunityApi.GetCustomerServiceAsync();
            if (myCustomerService != null)
            {
                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                {
                    SupportName = myCustomerService.ServiceName ?? "Doyen Support";
                    SupportDescription = myCustomerService.Description ?? "Doyen support team.";
                    SupportEmail = myCustomerService.ContactEmail ?? "support@doyentrading.com";
                    SupportPhone = myCustomerService.ContactPhone ?? "Not available.";
                    _startHourUtc = myCustomerService.StartHourUtc;
                    _endHourUtc = myCustomerService.EndHourUtc;
                    _daysOfWeek = myCustomerService.DaysOfWeek ?? new int[] { 1, 2, 3, 4, 5 };
                    ParseSupportHours(myCustomerService.StartHourUtc, myCustomerService.EndHourUtc,
                        myCustomerService.DaysOfWeek!, TimeZoneInfo.Local);
                    GetIsSupportAvailable();
                });
            }

            var versionInfo = await AppController.Instance.CommunityApi.GetVersionInfoAsync(
                new CrossExchange.WebAPI.Shared.Models.Shared.ApplicationVersion()
                {
                    Name = AppController.Instance.ApplicationName,
                    Version = AppController.Instance.ApplicationVersion,
                    ModulesVersion = AppController.Instance.ApplicationVersion,
                    Filename = string.Empty,
                    Description = string.Empty,
                    Architecture = string.Empty,
                    Changelog = string.Empty,
                    OperatingSystem = string.Empty,
                    ReleaseDate = DateTime.UtcNow,
                }
            );

            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (versionInfo != null)
                {
                    AppName = versionInfo.Name ?? "Doyen";
                    AppVersion = versionInfo.Version ?? "Unknown";
                    ReleaseNotes = versionInfo.Changelog ?? "No patch notes available.";
                    ReleaseDate = versionInfo.ReleaseDate.ToString("yyyy-MM-dd");
                }
                else
                {
                    AppName = "Unknown";
                    AppVersion = "Unknown";
                    ReleaseNotes = "No patch notes available.";
                }
            });
        }

        private void GetIsSupportAvailable()
        {
            DateTime now = DateTime.UtcNow;
            if (now.Hour >= _startHourUtc && now.Hour <= _endHourUtc && _daysOfWeek.Contains((int)now.DayOfWeek))
            {
                SupportAvailable = true;
            }
            else
            {
                SupportAvailable = false;
            }
        }

        private void ParseSupportHours(int startHourUtc, int endHourUtc, int[] daysUtc, TimeZoneInfo localTimeZone)
        {
            var dayNames = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.DayNames;
            var results = daysUtc.Select(day =>
            {
                var startUtc = new DateTime(2024, 1, 7 + day, startHourUtc, 0, 0, DateTimeKind.Utc);
                var endUtc = new DateTime(2024, 1, 7 + day, endHourUtc, 0, 0, DateTimeKind.Utc);

                var startLocal = TimeZoneInfo.ConvertTimeFromUtc(startUtc, localTimeZone);
                var endLocal = TimeZoneInfo.ConvertTimeFromUtc(endUtc, localTimeZone);

                return new DoyenSupportScheduleItem
                {
                    Day = ((DayOfWeek)day).ToString(),
                    Open = startLocal.ToString("HH:mm"),
                    Close = endLocal.ToString("HH:mm"),
                };
            });
            foreach (var result in results)
            {
                SupportSchedule.Add(result);
            }
        }
    }
}
