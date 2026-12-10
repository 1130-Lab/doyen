/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace CrossExchange.Doyen.Models
{
    public interface IDoyenSingleInstanceView
    {
        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }

        public string? InstanceKey { get; }

        public bool RequireGetKey { get; }

        public abstract string GetKey(ObservableObject viewModel);
    }
}
