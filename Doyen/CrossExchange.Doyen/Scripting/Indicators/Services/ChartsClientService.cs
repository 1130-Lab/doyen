/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Doyen.gRPC;
using Doyen.gRPC.Common;
using Doyen.gRPC.Indicators;
using Grpc.Net.Client;
using Serilog;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Scripting.Indicators.Services
{
    public class ChartsClientService : IAsyncDisposable
    {
        private readonly ChartsServer.ChartsServerClient _client;
        private readonly GrpcChannel _channel;
        private readonly SemaphoreSlim _dataLock = new SemaphoreSlim(1, 1);
        private CancellationTokenSource _streamingCts;

        public bool IsStreaming { get; private set; }

        public ChartsClientService(string serverAddress = "http://localhost:5000")
        {
            // Configure the channel with a retry policy
            var options = new GrpcChannelOptions
            {
                MaxRetryAttempts = 3,
                MaxReceiveMessageSize = null // No limit
            };

            _channel = GrpcChannel.ForAddress(serverAddress, options);
            _client = new ChartsServer.ChartsServerClient(_channel);
            _streamingCts = new CancellationTokenSource();
        }

        public async Task<InitializeIndicatorResponse> InitializeIndicatorAsync(string id, string symbol, string name)
        {
            await _dataLock.WaitAsync();
            try
            {
                var request = new InitializeIndicatorRequest
                {
                    Id = id,
                    Symbol = symbol,
                    Name = name,
                };

                var response = await _client.InitializeIndicatorAsync(request);

                if(response == null)
                {
                    return new InitializeIndicatorResponse
                    {
                        Success = false,
                        Reason = "No response from server."
                    };
                }

                return response;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing indicator: {ex.Message}");
                return new InitializeIndicatorResponse
                {
                    Success = false,
                    Reason = $"Communication error: {ex.Message}"
                };
            }
            finally
            {
                _dataLock.Release();
            }
        }

        public async Task<StartIndicatorResponse> StartIndicatorAsync(string indicatorId, DoyenCandlestick[] historicalData, string optionsJson = "")
        {
            await _dataLock.WaitAsync();
            try
            {
                if (string.IsNullOrEmpty(indicatorId))
                {
                    return new StartIndicatorResponse
                    {
                        Success = false,
                        Reason = "No active indicator. Please initialize an indicator first."
                    };
                }

                var request = new StartIndicatorRequest
                {
                    Id = indicatorId,
                    OptionsJsonDataResponse = optionsJson ?? ""
                };

                if (historicalData != null)
                {
                    request.HistoricalData.AddRange(historicalData);
                }

                return await _client.StartIndicatorAsync(request);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error starting indicator: {ex.Message}");
                return new StartIndicatorResponse
                {
                    Success = false,
                    Reason = $"Communication error: {ex.Message}"
                };
            }
            finally
            {
                _dataLock.Release();
            }
        }

        public async Task<StopIndicatorResponse> StopIndicatorAsync(string indicatorId)
        {
            await _dataLock.WaitAsync();
            try
            {
                if (string.IsNullOrEmpty(indicatorId))
                {
                    return new StopIndicatorResponse
                    {
                        Success = false,
                        Reason = "No active indicator. Please initialize an indicator first."
                    };
                }

                var request = new StopIndicatorRequest
                {
                    Id = indicatorId
                };

                StopIndicatorResponse response = await _client.StopIndicatorAsync(request);

                if(response == null)
                {
                    return new StopIndicatorResponse
                    {
                        Success = false,
                        Reason = "No response from server."
                    };
                }

                return response;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error starting indicator: {ex.Message}");
                return new StopIndicatorResponse
                {
                    Success = false,
                    Reason = $"Communication error: {ex.Message}"
                };
            }
            finally
            {
                _dataLock.Release();
            }
        }


        public async Task<List<IndicatorData>> ProcessDataAsync(string symbol, long timestamp, DoyenCandlestick[] candlesticks)
        {
            await _dataLock.WaitAsync();
            try
            {
                var request = new DataMessage
                {
                    Symbol = symbol,
                    Timestamp = timestamp
                };

                if (candlesticks != null)
                {
                    request.Candlesticks.AddRange(candlesticks);
                }

                List<IndicatorData> dataList = new List<IndicatorData>();
                // ProcessData returns a server stream, so we need to handle the streaming response
                using var call = _client.ProcessData(request);

                // Read the first response from the stream
                while (await call.ResponseStream.MoveNext(_streamingCts.Token))
                {
                    var response = call.ResponseStream.Current;
                    if (response != null && response.Data != null)
                    {
                        dataList.Add(response.Data);
                    }
                }

                return dataList;
            }
            catch (Exception ex)
            {
                Log.Logger.Error(ex, $"Error processing data: {ex.Message}");
                return new List<IndicatorData>();
            }
            finally
            {
                _dataLock.Release();
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                _streamingCts?.Dispose();
                if (_channel != null)
                {
                    await _channel.ShutdownAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error disposing gRPC channel: {ex.Message}");
            }
        }
    }
}