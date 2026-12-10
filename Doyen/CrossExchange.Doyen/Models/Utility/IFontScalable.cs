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
