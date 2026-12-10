/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Doyen.gRPC.Algorithms;
using CrossExchange.Doyen.Models;

namespace CrossExchange.Doyen.Interfaces
{
    public interface IAlgorithmManager : IAsyncDisposable
    {
        IReadOnlyCollection<string>? IgnoreList { get; }
        Task Initialize(IEnumerable<Models.DoyenExchange> exchanges, List<string> ignoreList);
        Task<InitializeAlgorithmResponse> InitializeAlgorithm(string algorithmName, InitializeAlgorithmRequest request, DoyenAlgorithm algorithm);
        Task<StartAlgorithmResponse> StartAlgorithm(StartAlgorithmRequest request);
        Task<StopAlgorithmResponse> StopAlgorithm(StopAlgorithmRequest request);
        Task<PauseAlgorithmResponse> PauseAlgorithm(PauseAlgorithmRequest request);
        Task<ResumeAlgorithmResponse> ResumeAlgorithm(ResumeAlgorithmRequest request);
        Task<ListAvailableAlgorithmsResponse> GetAlgorithms(ListAvailableAlgorithmsRequest request);
    }

    // Null Object Pattern implementation for when algorithms are disabled
    internal class NullAlgorithmManager : IAlgorithmManager
    {
        public IReadOnlyCollection<string>? IgnoreList => null;

        public Task Initialize(IEnumerable<Models.DoyenExchange> exchanges, List<string> ignoreList) =>
            Task.CompletedTask;

        public Task<InitializeAlgorithmResponse> InitializeAlgorithm(string algorithmName, InitializeAlgorithmRequest request, DoyenAlgorithm algorithm) =>
            Task.FromResult(new InitializeAlgorithmResponse { Success = false, Reason = "Algorithms feature is disabled" });

        public Task<StartAlgorithmResponse> StartAlgorithm(StartAlgorithmRequest request) =>
            Task.FromResult(new StartAlgorithmResponse { Success = false, Reason = "Algorithms feature is disabled" });

        public Task<StopAlgorithmResponse> StopAlgorithm(StopAlgorithmRequest request) =>
            Task.FromResult(new StopAlgorithmResponse { Success = false, Reason = "Algorithms feature is disabled" });

        public Task<PauseAlgorithmResponse> PauseAlgorithm(PauseAlgorithmRequest request) =>
            Task.FromResult(new PauseAlgorithmResponse { Success = false, Reason = "Algorithms feature is disabled" });

        public Task<ResumeAlgorithmResponse> ResumeAlgorithm(ResumeAlgorithmRequest request) =>
            Task.FromResult(new ResumeAlgorithmResponse { Success = false, Reason = "Algorithms feature is disabled" });

        public Task<ListAvailableAlgorithmsResponse> GetAlgorithms(ListAvailableAlgorithmsRequest request) =>
            Task.FromResult(new ListAvailableAlgorithmsResponse { Success = false, Reason = "Algorithms feature is disabled" });

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}