/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Models.Utility
{
    internal interface IFontScalable
    {
        public double LargeFontSize { get; set; }

        public double NormalFontSize { get; set; }

        public double SmallFontSize { get; set; }

        public double LargeIconSize { get; set; }

        public double NormalIconSize { get; set; }

        public double SmallIconSize { get; set; }

        public double LargeButtonWidth { get; set; }

        public double NormalButtonWidth { get; set; }

        public double SmallButtonWidth { get; set; }
    }
}
