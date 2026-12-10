/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.WebAPI.Shared.Clients;
using CrossExchange.WebAPI.Shared.Models.Public;
using SequelFilter;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class DoyenNewsFeedViewModel : FloatableDock, IDisposable
    {
        [ObservableProperty]
        private string _symbolFilter = string.Empty;

        [ObservableProperty]
        private HashSet<string> _symbolsList = AccountsController.Instance.GlobalAssets;

        // Observable collection for binding in the view
        [ObservableProperty]
        public ObservableCollection<News> _articles = new ObservableCollection<News>();

        [ObservableProperty]
        public NewsArticleViewModel _selectedArticle = new NewsArticleViewModel(
            new News()
            {
                Key = "",
                Publisher = "",
                PublishDate = DateTime.UtcNow,
                Symbol = "",
                Title = "",
                Source = "",
            }
        );

        private Dictionary<string, News> _newsArticles = new Dictionary<string, News>();

        private readonly NewsHubClient _newsHubClient;
        private SemaphoreSlim _newsLock = new SemaphoreSlim(1, 1);

        internal bool HasArticles => _newsArticles.Any();

        public DoyenNewsFeedViewModel()
        {
            _newsHubClient =
                HubsController.Instance.NewsHubClient
                ?? throw new System.InvalidOperationException("NewsHubClient is not initialized.");
            _newsHubClient.OnNewsReceived += _newsHubClient_OnNewsReceived;
        }

        public override async void Reload()
        {
            await ReloadArticles();
        }

        internal async Task InitializeAsync()
        {
            await GetLatestNewsAsync();
        }

        private async Task GetLatestNewsAsync()
        {
            await _newsLock.WaitAsync();
            try
            {
                if (
                    ConfigurationController.Instance.Username == null
                    || ConfigurationController.Instance.NewsFeatureKey == null
                )
                {
                    throw new System.Exception("Username or News Feature Key is not set.");
                }
                var news = await _newsHubClient.GetLatestNewsAsync();

                Articles.Clear();

                foreach (var article in news)
                {
                    if (article != null && article.Key != null)
                    {
                        AddOrUpdateArticle(article);
                    }
                }
            }
            finally
            {
                _newsLock.Release();
            }
        }

        private async void _newsHubClient_OnNewsReceived(News article)
        {
            await _newsLock.WaitAsync();
            try
            {
                AddOrUpdateArticle(article);
            }
            finally
            {
                _newsLock.Release();
            }
        }

        private void AddOrUpdateArticle(News article, bool readding = false)
        {
            if (article == null || string.IsNullOrEmpty(article.Key))
            {
                return;
            }

            if (!Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            {
                Avalonia.Threading.Dispatcher.UIThread.Invoke(() => AddOrUpdateArticle(article));
                return;
            }

            if (article == SelectedArticle.Article)
            {
                SelectedArticle.UpdateArticle(article);
                return;
            }
            else if (string.IsNullOrEmpty(SelectedArticle.Symbol))
            {
                SelectedArticle.LoadArticle(article);
            }

            if(readding)
            {
                Articles.Add(article);
            }
            else if (_newsArticles.TryGetValue(article.Key, out var existingArticle))
            {
                existingArticle.SentimentLabel = article.SentimentLabel;
                existingArticle.SentimentScore = article.SentimentScore;
                existingArticle.Summary = article.Summary;
                var articleDisplay = Articles.FirstOrDefault(a => a.Key == article.Key);
                if (articleDisplay != null)
                {
                    articleDisplay.SentimentLabel = article.SentimentLabel;
                    articleDisplay.SentimentScore = article.SentimentScore;
                    articleDisplay.Summary = article.Summary;
                }
            }
            else
            {
                article.Symbol = article.Symbol.Replace("USD", "");
                _newsArticles.Add(article.Key, article);
                Articles.Add(article);
            }
        }

        /// <summary>
        /// Reloads all articles to refresh the UI
        /// </summary>
        internal async Task ReloadArticles()
        {
            if (!Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            {
                await Avalonia.Threading.Dispatcher.UIThread.Invoke(ReloadArticles);
                return;
            }

            // Clear and repopulate the observable collection
            Articles.Clear();

            foreach (var article in _newsArticles.Values)
            {
                Articles.Add(article);
            }

            // Apply current filter
            await FilterNews();
        }

        [RelayCommand]
        private async Task ClearFilter()
        {
            SymbolFilter = string.Empty;
            await FilterNews();
        }

        [RelayCommand]
        private async Task FilterNews()
        {
            bool filter = !string.IsNullOrEmpty(SymbolFilter);            
            Articles.Clear();
            foreach (var article in _newsArticles.Values)
            {
                if (article != null && article.Key != null && (!filter || article.Symbol == SymbolFilter))
                {
                    AddOrUpdateArticle(article, true);
                }
            }
        }

        public void Dispose()
        {
            if (_newsHubClient != null)
            {
                _newsHubClient.OnNewsReceived -= _newsHubClient_OnNewsReceived;
            }
            _newsLock?.Dispose();
            _newsArticles.Clear();
            Articles.Clear();
            SymbolsList?.Clear();
        }
    }
}
