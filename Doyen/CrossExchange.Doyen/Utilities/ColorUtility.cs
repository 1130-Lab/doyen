/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Media;
using System;

namespace CrossExchange.Doyen.Utilities
{
    internal class ColorUtility
    {
        internal static IBrush GetColorFromString(string input)
        {
            if (string.IsNullOrEmpty(input))
                return new SolidColorBrush(Colors.Gray);

            // Create a hash from the string
            int hash = GetStableHashCode(input);

            // Use the hash to generate HSL values
            // Hue: Use entire hash range (0-360 degrees)
            double hue = Math.Abs(hash % 360);

            // Convert HSL to RGB
            (byte r, byte g, byte b) = HslToRgb(hue, 0.7, 0.8);

            // Create and return a SolidColorBrush with the color
            return new SolidColorBrush(Color.FromRgb(r, g, b));
        }
        /// <summary>
        /// Creates a stable hash code that will be the same across different runs
        /// </summary>
        private static int GetStableHashCode(string input)
        {
            unchecked // Allow arithmetic overflow
            {
                int hash = 23;
                foreach (char c in input)
                {
                    hash = hash * 31 + c;
                }
                return hash;
            }
        }

        /// <summary>
        /// Converts HSL color values to RGB
        /// </summary>
        private static (byte r, byte g, byte b) HslToRgb(double hue, double saturation, double lightness)
        {
            // Ensure parameters are in valid ranges
            hue = hue % 360;
            saturation = Math.Clamp(saturation, 0, 1);
            lightness = Math.Clamp(lightness, 0, 1);

            double c = (1 - Math.Abs(2 * lightness - 1)) * saturation;
            double x = c * (1 - Math.Abs((hue / 60) % 2 - 1));
            double m = lightness - c / 2;

            double rTemp, gTemp, bTemp;

            if (hue < 60)
            {
                (rTemp, gTemp, bTemp) = (c, x, 0);
            }
            else if (hue < 120)
            {
                (rTemp, gTemp, bTemp) = (x, c, 0);
            }
            else if (hue < 180)
            {
                (rTemp, gTemp, bTemp) = (0, c, x);
            }
            else if (hue < 240)
            {
                (rTemp, gTemp, bTemp) = (0, x, c);
            }
            else if (hue < 300)
            {
                (rTemp, gTemp, bTemp) = (x, 0, c);
            }
            else
            {
                (rTemp, gTemp, bTemp) = (c, 0, x);
            }

            byte r = (byte)Math.Round((rTemp + m) * 255);
            byte g = (byte)Math.Round((gTemp + m) * 255);
            byte b = (byte)Math.Round((bTemp + m) * 255);

            return (r, g, b);
        }
    }
}
