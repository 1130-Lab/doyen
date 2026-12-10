/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
namespace CrossExchange.Doyen.ViewModels
{
    internal class NewsViewModelFactory
    {
        public static object? CreateNewsFeedViewModel()
        {
#if FREE || DEBUG_FREE
            return null;
#else
            return new DoyenNewsFeedViewModel(); 
#endif
        }
    }

    // Placeholder for when news is disabled
    internal class DisabledNewsFeedViewModel
    {
        public string Message => "News feature is not available in this build or subscription.";
    }
}