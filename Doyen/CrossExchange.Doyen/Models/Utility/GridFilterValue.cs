/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using System.Reflection;

namespace CrossExchange.Doyen.Models
{
    /// <summary>
    /// Simplified GridFilterValue class - replaced by GridFilterValueControl for most functionality
    /// This class is kept for backward compatibility but should be deprecated
    /// </summary>
    internal class GridFilterValue
    {
        internal required PropertyInfo PropertyInfo { get; set; }
        internal TextBox? TextBox { get; set; }
        internal NumericUpDown? NumericUpDown { get; set; }
        internal DatePicker? DatePicker { get; set; }
        internal TimePicker? TimePicker { get; set; }
        internal CheckBox? CheckBox { get; set; }
        internal ComboBox? ComboBox { get; set; }
    }
}
