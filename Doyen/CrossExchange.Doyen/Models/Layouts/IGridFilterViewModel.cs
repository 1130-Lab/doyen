/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using SequelFilter;

namespace CrossExchange.Doyen.Models.Layouts
{
    internal interface IGridFilterViewModel
    {
        Action<string>? OnExceptionThrown { get; set; }
        GridFilter GridFilter { get; set; }
        ExecutableExpression? GridFilterExpression { get; set; }
        string? GridFilterString { get; set; }

        void UpdateGridFilter(GridFilter newFilter);

        void ApplyGridFilter();
    }
}
