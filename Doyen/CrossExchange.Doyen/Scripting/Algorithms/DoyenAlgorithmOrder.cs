/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Doyen.Models;
using CrossExchange.Models.Enums;

namespace CrossExchange.Doyen.Scripting.Algorithms
{
    internal class DoyenAlgorithmOrder
    {
        internal required DoyenAlgorithm Algorithm { get; set; }
        internal required CEExchangeType Exchange { get; set; }
        internal required DoyenOrder Order { get; set; }
    }
}
