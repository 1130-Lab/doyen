/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;

namespace CrossExchange.Doyen.Utilities
{
    internal class UrlHelper
    {
        /// <summary>
        /// Extracts the root domain from a URL
        /// </summary>
        /// <param name="url">The full URL (e.g., https://www.crypto.news/article/123)</param>
        /// <returns>The root domain (e.g., crypto.news)</returns>
        internal static string GetRootDomain(string url)
        {
            if (string.IsNullOrEmpty(url))
                return string.Empty;

            try
            {
                // Ensure URL has a scheme
                if (!url.Contains("://"))
                    url = "https://" + url;

                var uri = new Uri(url);

                // Get the host (e.g., www.crypto.news)
                string host = uri.Host;

                // Split by dots
                string[] parts = host.Split('.');

                // Handle cases like www.example.com vs example.com vs subdomain.example.co.uk
                if (parts.Length > 2)
                {
                    // Check for country code TLDs with second-level domains (like .co.uk, .com.au)
                    if (parts.Length > 3 && parts[^2].Length <= 3 && parts[^1].Length <= 3)
                        return $"{parts[^3]}.{parts[^2]}.{parts[^1]}";

                    // Remove 'www' if it's the first part
                    if (parts[0].Equals("www", StringComparison.OrdinalIgnoreCase))
                        return string.Join(".", parts.Skip(1));

                    // For other subdomains, return the main domain
                    return $"{parts[^2]}.{parts[^1]}";
                }

                // Already a root domain
                return host;
            }
            catch
            {
                // Return original or empty if parsing fails
                return url;
            }
        }
    }
}
