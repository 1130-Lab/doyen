/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Scripting;
using CrossExchange.Doyen.ViewModels.Utility;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace CrossExchange.Doyen.ViewModels
{
    public partial class AlgorithmDataSubscription : FontScalableViewModel
    {
        [ObservableProperty]
        private string _exchange = string.Empty;

        [ObservableProperty]
        private string _symbol = string.Empty;

        [ObservableProperty]
        private string _status = "None";
    }

    internal partial class AlgorithmStatusViewModel : FontScalableViewModel
    {
        [ObservableProperty]
        private DoyenAlgorithm? _algorithm;

        [ObservableProperty]
        private string? _algorithmId = "ID 10-1198";
        
        [ObservableProperty]
        private string? _algorithmName = "Default Algorithm";

        [ObservableProperty]
        private string? _status = "Initialized";

        [ObservableProperty]
        private string? _settings = "Default Settings";

        [ObservableProperty]
        private ObservableCollection<AlgorithmDataSubscription>? _subscriptions = new ObservableCollection<AlgorithmDataSubscription>();

        [ObservableProperty]
        private ObservableCollection<DoyenOrder> _orders = new ObservableCollection<DoyenOrder>();

        [ObservableProperty]
        private int _totalOrders = 0;

        [ObservableProperty]
        private int _openOrders = 0;

        [ObservableProperty]
        private int _rejectedOrders = 0;

        [ObservableProperty]
        private int _cancelledOrders = 0;

        [ObservableProperty]
        private int _totalTrades = 0;

        [ObservableProperty]
        private string _totalVolume = "N/A";

        private Dictionary<string, decimal> _assetVolumes = new Dictionary<string, decimal>();

        public AlgorithmStatusViewModel()
        {
            // Default constructor for initialization
            AlgorithmId = "N/A";
            AlgorithmName = "N/A";
            Status = "N/A";
            Settings = "N/A";
            // Initialize collections
            Orders = new ObservableCollection<DoyenOrder>();
        }

        public AlgorithmStatusViewModel(DoyenAlgorithm algorithm)
        {
            InitializeAlgorithm(algorithm);
        }

        internal void InitializeAlgorithm(DoyenAlgorithm algorithm)
        {
            Algorithm = algorithm;
            algorithm.InitializeEvent += Algorithm_InitializeEvent;
            algorithm.StartEvent += Algorithm_StartEvent;
            algorithm.PauseEvent += Algorithm_PauseEvent;
            algorithm.ResumeEvent += Algorithm_ResumeEvent;
            algorithm.StopEvent += Algorithm_StopEvent;
            algorithm.DataSubscribedEvent += Algorithm_DataSubscribedEvent;
            algorithm.CancelOrderEvent += Algorithm_CancelOrderEvent;
            algorithm.SendOrderEvent += Algorithm_SendOrderEvent;
            algorithm.UpdateOrderEvent += Algorithm_UpdateOrderEvent;
            AlgorithmId = algorithm.Id;
            AlgorithmName = algorithm.Name;
            Status = algorithm.State.ToString();
            Settings = algorithm.Settings?.ToString() ?? string.Empty; // Assuming Settings is a string representation

            // Initialize collections
            Orders = new ObservableCollection<DoyenOrder>();

            // Calculate totals
            TotalOrders = algorithm.Orders.Count;
            RejectedOrders = algorithm.Orders.Values.Count(o => o.Status == CrossExchange.Models.Enums.CEOrderStatus.Rejected);
            CancelledOrders = algorithm.Orders.Values.Count(o => o.Status == CrossExchange.Models.Enums.CEOrderStatus.Cancelled);
            OpenOrders = algorithm.Orders.Values.Count(o => o.Status == CrossExchange.Models.Enums.CEOrderStatus.Open);
            TotalTrades = algorithm.Trades.Count; // Assuming Trades is a collection in DoyenAlgorithm
            TotalVolume = "N/A";
        }

        private void Algorithm_InitializeEvent(DoyenAlgorithm algorithm, global::Doyen.gRPC.Algorithms.InitializeAlgorithmResponse stopAlgorithmResponse)
        {
            UpdateStatus();
        }

        private void Algorithm_StartEvent(DoyenAlgorithm algorithm, global::Doyen.gRPC.Algorithms.StartAlgorithmResponse stopAlgorithmResponse)
        {
            UpdateStatus();
        }

        private void Algorithm_PauseEvent(DoyenAlgorithm algorithm, global::Doyen.gRPC.Algorithms.PauseAlgorithmResponse stopAlgorithmResponse)
        {
            UpdateStatus();
        }

        private void Algorithm_ResumeEvent(DoyenAlgorithm algorithm, global::Doyen.gRPC.Algorithms.ResumeAlgorithmResponse stopAlgorithmResponse)
        {
            UpdateStatus();
        }

        private void Algorithm_StopEvent(DoyenAlgorithm algorithm, global::Doyen.gRPC.Algorithms.StopAlgorithmResponse stopAlgorithmResponse)
        {
            UpdateStatus();
        }

        private void Algorithm_DataSubscribedEvent(DoyenAlgorithm algorithm, global::Doyen.gRPC.Algorithms.SymbolDataRequest request, global::Doyen.gRPC.Algorithms.SymbolDataResponse response)
        {
            if (Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            {
                if (Subscriptions != null)
                {
                    Subscriptions.Add(new AlgorithmDataSubscription
                    {
                        Exchange = Converters.GrpcExchanges[request.Exchange].ToString(),
                        Symbol = request.Symbol,
                        Status = response.Success ? "Subscribed" : "Failure"
                    });
                }
            }
            else
            {
                Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                {
                    Algorithm_DataSubscribedEvent(algorithm, request, response);
                });
            }
        }

        private void Algorithm_SendOrderEvent(DoyenAlgorithm algorithm, DoyenOrder order, global::Doyen.gRPC.Algorithms.SendOrderRequest request, global::Doyen.gRPC.Algorithms.SendOrderResponse response)
        {
            if (Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            {
                if (Orders != null)
                {
                    Orders.Add(order);
                    if (order.Status == CrossExchange.Models.Enums.CEOrderStatus.Rejected)
                    {
                        RejectedOrders++;
                    }
                    else
                    {
                        OpenOrders++;
                    }
                    TotalOrders++;
                }
            }
            else
            {
                Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                {
                    Algorithm_SendOrderEvent(algorithm, order, request, response);
                });
            }
        }

        private void Algorithm_CancelOrderEvent(DoyenAlgorithm algorithm, DoyenOrder order, global::Doyen.gRPC.Algorithms.CancelOrderRequest request, global::Doyen.gRPC.Algorithms.CancelOrderResponse response)
        {
            if (Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            {
            }
            else
            {
                Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                {
                    Algorithm_CancelOrderEvent(algorithm, order, request, response);
                });
            }
        }

        private void Algorithm_UpdateOrderEvent(DoyenAlgorithm algorithm, DoyenOrder order, global::Doyen.gRPC.Algorithms.OrderStatusUpdateMessage message, global::Doyen.gRPC.Algorithms.OrderStatusUpdateAck ack)
        {
            if (Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            {
                if(order.TerminalStatus)
                {
                    OpenOrders--;
                }
                switch(order.Status)
                {
                    case CrossExchange.Models.Enums.CEOrderStatus.Filled:
                        TotalTrades++;
                        UpdateVolume(order.Symbol!, order.Value);
                        break;
                    case CrossExchange.Models.Enums.CEOrderStatus.Cancelled:
                        CancelledOrders++;
                        break;
                    case CrossExchange.Models.Enums.CEOrderStatus.Rejected:
                        RejectedOrders++;
                        break;
                }
            }
            else
            {
                Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                {
                    Algorithm_UpdateOrderEvent(algorithm, order, message, ack);
                });
            }
        }

        private void UpdateStatus()
        {
            if (Algorithm == null)
            {
                Status = "Uninitialized";
            }
            else
            {
                Status = Algorithm.State.ToString();
            }
        }

        private void UpdateVolume(string asset, decimal volume)
        {
            if (_assetVolumes.ContainsKey(asset))
            {
                _assetVolumes[asset] += volume;
            }
            else
            {
                _assetVolumes[asset] = volume;
            }
            TotalVolume = string.Join(", ", _assetVolumes.Select(kv => $"{kv.Key}: {kv.Value}"));
        }
    }
}
