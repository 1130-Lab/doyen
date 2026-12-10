/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
namespace Drasil.VenueSharp
{
    public class SocketConfig
    {
        public string? DataPublisherAddress { get; set; }
        public int DataPublisherPort { get; set; }

        public string? DataRouterAddress { get; set; }
        public int DataRouterPort { get; set; }

        public string? OrderRouterAddress { get; set; }
        public int OrderRouterPort { get; set; }

        public string? OrderPublisherAddress { get; set; }
        public int OrderPublisherPort { get; set; }
    }
}
