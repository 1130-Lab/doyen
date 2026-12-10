/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;

namespace CrossExchange.Doyen.Utilities
{
    internal static class EncryptionHelper
    {
        internal static string? ReadSecureString(SecureString? secure)
        {
            if (secure == null) return null;
            IntPtr ptr = IntPtr.Zero;
            try
            {
                ptr = Marshal.SecureStringToGlobalAllocUnicode(secure);
                return Marshal.PtrToStringUni(ptr);
            }
            finally
            {
                // zero and free the unmanaged buffer
                Marshal.ZeroFreeGlobalAllocUnicode(ptr);
            }
        }

        // Encrypt a file with a password
        internal static void EncryptTextToFile(string text, string outputFile, string configKey)
        {
            if (configKey == null)
            {
                throw new Exception("Config key is not set. Please set the config key before encrypting.");
            }

            // Generate a Key and IV from the password
            using var aes = Aes.Create();
            var salt = GenerateSalt();
            using var key = new Rfc2898DeriveBytes(configKey, salt, 100_000, HashAlgorithmName.SHA256);

            aes.Key = key.GetBytes(32); // AES-256
            aes.IV = key.GetBytes(16);  // AES block size

            using var fsOutput = new FileStream(outputFile, FileMode.Create);
            fsOutput.Write(salt, 0, salt.Length); // Save salt at beginning of file
            using var cryptoStream = new CryptoStream(fsOutput, aes.CreateEncryptor(), CryptoStreamMode.Write);
            using var input = new StreamWriter(cryptoStream);
            input.Write(text);
        }

        // Decrypt a file with a password
        internal static string DecryptFileToText(string inputFile, string configKey)
        {
            if (configKey == null)
            {
                throw new Exception("Config key is not set. Please set the config key before encrypting.");
            }

            using var fsInput = new FileStream(inputFile, FileMode.Open);

            byte[] salt = new byte[16];
            fsInput?.Read(salt, 0, salt.Length);

            using var aes = Aes.Create();
            using var key = new Rfc2898DeriveBytes(configKey, salt, 100_000, HashAlgorithmName.SHA256);
            aes.Key = key.GetBytes(32);
            aes.IV = key.GetBytes(16);

            using var cryptoStream = new CryptoStream(fsInput!, aes.CreateDecryptor(), CryptoStreamMode.Read);
            using var reader = new StreamReader(cryptoStream);
            return reader.ReadToEnd();
        }

        /*
        private static string GetUnsafeConfigKey()
        {
            IntPtr unmanaged = IntPtr.Zero;
            unmanaged = Marshal.SecureStringToGlobalAllocUnicode(AppController.ConfigKey);
            return Marshal.PtrToStringUni(unmanaged) ?? throw new Exception("Failed to convert SecureString to string.");
        }
        */

        private static byte[] GenerateSalt()
        {
            byte[] salt = new byte[16];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(salt);
            return salt;
        }
    }
}
