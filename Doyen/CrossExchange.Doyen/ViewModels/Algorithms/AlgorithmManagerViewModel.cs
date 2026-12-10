/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels.Utility;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class AlgorithmManagerViewModel : FontScalableViewModel
    {
        public delegate void AlgorithmSelectedEventHandler(AlgorithmManagerViewModel sender, DoyenAlgorithm algorithm);
        public event AlgorithmSelectedEventHandler? AlgorithmSelected;

        [ObservableProperty]
        private AlgorithmListViewModel _algorithmListViewModel;

        [ObservableProperty]
        private AlgorithmStatusViewModel _selectedAlgorithmStatusViewModel;

        private Dictionary<DoyenAlgorithm, AlgorithmStatusViewModel> _algorithmStatusViewModels = new Dictionary<DoyenAlgorithm, AlgorithmStatusViewModel>();

        public AlgorithmManagerViewModel()
        {
            _algorithmListViewModel = new AlgorithmListViewModel();
            _selectedAlgorithmStatusViewModel = new AlgorithmStatusViewModel();

            _algorithmListViewModel.AlgorithmUpdated += _algorithmListViewModel_AlgorithmUpdated;
            _algorithmListViewModel.AlgorithmSelected += OnAlgorithmSelected;
        }

        private void _algorithmListViewModel_AlgorithmUpdated(DoyenAlgorithm algorithm)
        {
            if(_algorithmStatusViewModels.TryGetValue(algorithm, out var statusViewModel))
            {
                _algorithmStatusViewModels[algorithm] = statusViewModel;
            }
            else
            {
                // Create a new status view model for the algorithm
                statusViewModel = new AlgorithmStatusViewModel(algorithm);
                _algorithmStatusViewModels[algorithm] = statusViewModel;
                OnAlgorithmSelected(algorithm);
            }
        }

        private void OnAlgorithmSelected(DoyenAlgorithm algorithm)
        {
            // Update the status view model with the selected algorithm
            if(_algorithmStatusViewModels.TryGetValue(algorithm, out var statusViewModel))
            {
                SelectedAlgorithmStatusViewModel = statusViewModel;
            }
            else
            {
                // Create a new status view model if it doesn't exist
                statusViewModel = new AlgorithmStatusViewModel(algorithm);
                _algorithmStatusViewModels[algorithm] = statusViewModel;
            }
            // Notify external listeners
            AlgorithmSelected?.Invoke(this, algorithm);
        }

        internal async Task LoadAlgorithms()
        {
            if (AppController.Instance.DoyenAlgorithmManager == null) throw new System.InvalidOperationException("DoyenAlgorithmManager is not initialized.");

            var algorithms = await AppController.Instance.DoyenAlgorithmManager.GetAlgorithms(new global::Doyen.gRPC.Algorithms.ListAvailableAlgorithmsRequest() { NameFilter = string.Empty });
            if(algorithms != null && algorithms.Algorithms.Count > 0)
            {
                foreach (var algo in algorithms.Algorithms)
                {
                    if (!AlgorithmListViewModel.AlgorithmScriptList.Contains(algo.Name))
                    {
                        AlgorithmListViewModel.AlgorithmScriptList.Add(algo.Name);
                    }
                }
            }
            // Load available algorithm scripts from the Algorithms directory
            else if (Directory.Exists(Paths.Algorithms))
            {
                var files = Directory.GetFiles(Paths.Algorithms, "*.py");
                foreach (var file in files)
                {
                    string script = Path.GetFileName(file);
                    
                    // Skip files in the ignore list
                    if (AppController.Instance.DoyenAlgorithmManager != null && 
                        AppController.Instance.DoyenAlgorithmManager.IgnoreList != null &&
                        AppController.Instance.DoyenAlgorithmManager.IgnoreList.Contains(script))
                    {
                        continue;
                    }
                    
                    string scriptName = Path.GetFileNameWithoutExtension(file);
                    if (!AlgorithmListViewModel.AlgorithmScriptList.Contains(scriptName))
                    {
                        AlgorithmListViewModel.AlgorithmScriptList.Add(scriptName);
                    }
                }
            }
        }

        // Method to refresh the algorithm list from the file system
        public void RefreshAlgorithmScripts()
        {
            AlgorithmListViewModel.AlgorithmScriptList.Clear();
            _ = LoadAlgorithms();
        }

        // Method to get an algorithm by ID
        public DoyenAlgorithm? GetAlgorithmById(string id)
        {
            return AlgorithmListViewModel.Algorithms.FirstOrDefault(a => a.Id == id);
        }

        // Method to remove an algorithm
        public void RemoveAlgorithm(DoyenAlgorithm algorithm)
        {
            AlgorithmListViewModel.Algorithms.Remove(algorithm);
            
            // If this was the selected algorithm, clear the status view
            if (SelectedAlgorithmStatusViewModel.AlgorithmId == algorithm.Id)
            {
                SelectedAlgorithmStatusViewModel = new AlgorithmStatusViewModel();
            }
        }

        // Method to update algorithm state
        public void UpdateAlgorithmState(string algorithmId, AlgoState newState)
        {
            var algorithm = GetAlgorithmById(algorithmId);
            if (algorithm != null)
            {
                algorithm.State = newState;
                
                // Update status view if this is the selected algorithm
                if (SelectedAlgorithmStatusViewModel.AlgorithmId == algorithmId)
                {
                    SelectedAlgorithmStatusViewModel.Status = newState.ToString();
                }
            }
        }
    }
}
