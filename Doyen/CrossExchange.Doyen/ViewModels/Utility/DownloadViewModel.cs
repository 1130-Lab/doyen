using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.WebAPI.Shared.Models.Public;
using CrossExchange.WebAPI.Shared.Models.Shared;
using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class DownloadViewModel : FontScalableViewModel
    {
        internal Action? ShowView;
        internal Action? HideView;
        internal Action<string>? FileDownloaded;

        [ObservableProperty]
        private string _downloadTitle = string.Empty;

        [ObservableProperty]
        private string _platformIcon = "MicrosoftWindows";

        [ObservableProperty]
        private string _platformName = "Windows";

        [ObservableProperty]
        private string _architectureName = "x64";

        [ObservableProperty]
        private string _version = "1.0";

        [ObservableProperty]
        private string _description = string.Empty;

        [ObservableProperty]
        private string _markdownNotes = string.Empty;

        [ObservableProperty]
        private double _downloadProgress;

        [ObservableProperty]
        private bool _installing = false;

        internal readonly ApplicationVersion VersionInfo;
        private readonly string? _urlOverride;

        public DownloadViewModel(ApplicationVersion version, string? urlOverride = null)
        {
            VersionInfo = version ?? throw new ArgumentNullException(nameof(version));
            _urlOverride = urlOverride;
            Version = version.Version;
            DownloadTitle = version.Name + " v" + version.Version;
            PlatformName = version.OperatingSystem.ToString();
            PlatformIcon = GetPlatformIcon(PlatformName);
            Description = version.Description;
            MarkdownNotes = version.Changelog;
        }

        public void Hide()
        {
            HideView?.Invoke();
        }

        public void Show()
        {
            ShowView?.Invoke();
        }

        public static string GetPlatformIcon(string os)
        {
            return os switch
            {
                "Windows" => "MicrosoftWindows",
                "Linux" => "Linux",
                "MacOS" => "Apple",
                _ => "QuestionMarkCircle"
            };
        }

        [RelayCommand]
        private async Task DownloadFile()
        {
            Installing = true;
            DownloadLink downloadLink;
            if (_urlOverride != null)
            {
                downloadLink = new DownloadLink() { DownloadUrl = _urlOverride };
            }
            else
            {
                downloadLink = await AppController.Instance.CommunityApi.GetDownloadLink(VersionInfo);
            }
            if (downloadLink == null || string.IsNullOrEmpty(downloadLink.DownloadUrl))
            {
                NotificationController.Instance.Show("Download Error", "Failed to retrieve download link.", Avalonia.Controls.Notifications.NotificationType.Error);
                return;
            }
            string fileName = Path.Combine(Paths.UserData, Path.GetFileName(new Uri(downloadLink.DownloadUrl).LocalPath));
            await DownloadFileAsync(downloadLink.DownloadUrl,
                fileName,
                new Progress<double>(
                    (progress) =>
                    {
                        DownloadProgress = progress;
                    })
                );
            Installing = false;
            FileDownloaded?.Invoke(fileName);
        }

        private async Task DownloadFileAsync(string url, string destinationPath, IProgress<double>? progress = null)
        {
            using var httpClient = new HttpClient();
            using var response = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? -1L;
            var canReportProgress = totalBytes != -1 && progress != null;

            await using var contentStream = await response.Content.ReadAsStreamAsync();
            await using var fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);

            var buffer = new byte[81920];
            long totalRead = 0;
            int read;
            while ((read = await contentStream.ReadAsync(buffer)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, read));
                totalRead += read;
                if (canReportProgress)
                {
                    double percent = (double)totalRead / totalBytes * 100;
                    progress!.Report(percent);
                }
            }
        }

        public static string GetKey(ApplicationVersion versionInfo)
        {
            return $"{versionInfo.Name}_{versionInfo.Version}_{versionInfo.Architecture}_{versionInfo.OperatingSystem}";
        }
    }
}
