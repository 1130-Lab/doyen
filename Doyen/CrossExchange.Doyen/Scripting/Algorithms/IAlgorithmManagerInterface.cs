/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Doyen.Models;
using System.Collections.Generic;

namespace CrossExchange.Doyen.Scripting.Algorithms
{
    internal interface IAlgorithmManagerInterface
    {

        public void Initialize(string serverAddress, string clientAddress, IEnumerable<Models.DoyenExchange> exchanges, List<string> ignoreList);

        public void InitializeAlgorithm(string algorithmName, string algorithmId, out DoyenAlgorithm newAlgorithm);

        public void StartAlgorithm(string algorithmId, string optionsJson);

        public void PauseAlgorithm(string algorithmId);

        public void ResumeAlgorithm(string algorithmId);

        public void StopAlgorithm(string algorithmId);
    }
}
