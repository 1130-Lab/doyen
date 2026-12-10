/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.WebAPI.Shared.Clients;
using System;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Interfaces
{
    internal interface INewsManager
    {
        NewsHubClient? NewsHubClient { get; }
        Task ConnectAsync(string username, string authToken);
        void Disconnect();
    }

    // Null Object Pattern implementation for when news is disabled
    internal class NullNewsManager : INewsManager
    {
        public NewsHubClient? NewsHubClient => null;

        public Task ConnectAsync(string username, string authToken) => Task.CompletedTask;
        public void Disconnect() { }
    }

    // Real implementation wrapper
    internal class NewsManager : INewsManager
    {
        public NewsHubClient? NewsHubClient { get; private set; }

        public async Task ConnectAsync(string username, string authToken)
        {
            NewsHubClient = new NewsHubClient(Controllers.ConfigurationController.Instance.RoutesConfiguration.NewsHub, authToken);
            await NewsHubClient.StartAsync();
        }
        

        public void Disconnect()
        {
            NewsHubClient = null;
        }
    }
}