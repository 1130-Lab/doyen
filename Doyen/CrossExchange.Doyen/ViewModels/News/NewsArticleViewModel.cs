/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.Views;
using CrossExchange.WebAPI.Shared.Models.Public;
using SequelFilter;

namespace CrossExchange.Doyen.ViewModels
{
    public partial class NewsArticleViewModel : ObservableValidator
    {
        public readonly News Article;

        [ObservableProperty]
        private string _publishDate = "Today?";

        [ObservableProperty]
        private string _title = "Placeholder Name";

        [ObservableProperty]
        private string _publisher = "Placeholder News Network";

        [ObservableProperty]
        private string _symbol = "IDK";

        [ObservableProperty]
        private string _link = "https://example.com/article";

        [ObservableProperty]
        private string _summary = string.Empty;

        [ObservableProperty]
        private bool _summaryLoaded = false;

        [ObservableProperty]
        private string _sentimentLabel = string.Empty;

        [ObservableProperty]
        private IBrush _symbolColor = Brushes.White;

        [ObservableProperty]
        private IBrush _sentimentLabelColor = Brushes.Transparent;

        [ObservableProperty]
        private string _sentimentScore = string.Empty;

        [ObservableProperty]
        private bool _sentimentLoaded = false;

        [ObservableProperty]
        private string _progressText = "Loading article . . .";

        [ObservableProperty]
        private bool _isAnalyzing = true;

        [ObservableProperty]
        [Range(0d, 100d)]
        private double _tasksComplete = 0d;

        public NewsArticleViewModel(News article)
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                Article = new News()
                {
                    Key = "designmode",
                    Publisher = "Design Mode News",
                    PublishDate = DateTime.UtcNow,
                    Symbol = "DM",
                    Title = "Design Mode Article",
                    Source = "https://example.com/designmode",
                };
                return;
            }
            Article = article;
            LoadArticle(article);        
        }

        protected override void OnPropertyChanging(PropertyChangingEventArgs e)
        {
            base.OnPropertyChanging(e);
        }

        public bool LoadArticle(News news)
        {
            if (
                news == null
                || news.Title == null
                || news.Symbol == null
                || news.Publisher == null
                || news.Source == null
            )
            {
                IsAnalyzing = false;
                ProgressText = "Failed to load article.";
                return false;
            }
            else
            {
                Symbol = news.Symbol.Replace("USD", "");
                SymbolColor = SymbolMappingHelper.GetSymbolColor(news.Symbol);
                Title = news.Title!;
                Publisher = UrlHelper.GetRootDomain(news.Source);
                PublishDate = news.PublishDate.ToString("yyyy-MM-dd");
                Link = news.Source!;
                SummaryLoaded = false;
                SentimentLoaded = false;
                TasksComplete = 33d;
                ProgressText = $"Analysis in progress . . .";
                if (news.Summary != null || news.SentimentLabel != null)
                {
                    UpdateArticle(news);
                }
                else
                {
                    SummaryLoaded = false;
                    SentimentLoaded = false;
                }
                return true;
            }
        }

        public void UpdateArticle(News news)
        {
            if (!SummaryLoaded)
            {
                Summary = news.Summary ?? string.Empty;
                SummaryLoaded = !string.IsNullOrEmpty(Summary);
            }
            if (!SentimentLoaded)
            {
                SentimentLabel = news.SentimentLabel ?? string.Empty;
                SentimentScore = news.SentimentScore?.ToString("F2") ?? "0.00";
                SentimentLoaded = news.SentimentLabel != null;
            }
        }

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.PropertyName == nameof(SentimentLoaded))
            {
                TasksComplete += 33d;
                ProgressText = $"Sentiment loaded . . .";
            }
            else if (e.PropertyName == nameof(SummaryLoaded))
            {
                TasksComplete += 33d;
                ProgressText = $"Summary loaded . . .";
            }
            else if (e.PropertyName == nameof(SentimentLabel))
            {
                if (SentimentLabel.ToLower() == "positive")
                {
                    SentimentLabelColor = Brushes.DarkGreen;
                }
                else if (SentimentLabel.ToLower() == "negative")
                {
                    SentimentLabelColor = Brushes.DarkRed;
                }
                else if (SentimentLabel.ToLower() == "neutral")
                {
                    SentimentLabelColor = Brushes.Gray;
                }
            }
            if (TasksComplete == 99d)
            {
                IsAnalyzing = false;
                ProgressText = "Analysis complete!";
            }
        }
    }
}
