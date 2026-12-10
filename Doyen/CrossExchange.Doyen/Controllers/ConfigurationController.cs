/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.IO;
using System.Text.Json;
using Avalonia.Controls;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.Views;
using CrossExchange.WebAPI.Shared.Models.Enum;
using CrossExchange.WebAPI.Shared.Models.Public;

namespace CrossExchange.Doyen.Controllers
{
    internal class ConfigurationController
    {
        private static ConfigurationController _instance = new Lazy<ConfigurationController>().Value;
        internal static ConfigurationController Instance =>
            _instance ?? throw new InvalidOperationException("ConfigurationController instance is not initialized.");

        internal DoyenUserAppConfiguration AppConfiguration = new DoyenUserAppConfiguration();
        internal DoyenChatConfiguration ChatConfiguration = new DoyenChatConfiguration();
        internal DoyenUserHotkeyConfiguration HotkeyConfiguration = new DoyenUserHotkeyConfiguration()
        {
            AccountHotKeys = HotkeysHelper.DefaultAccountHotKeys,
            TraderHotKeys = HotkeysHelper.DefaultTraderHotKeys,
            GlobalHotKeys = HotkeysHelper.DefaultGlobalHotkeys,
        };
        internal DoyenUserSymbolConfiguration? SymbolConfiguration;

        private Routes? _routesConfiguration = null;
        internal Routes RoutesConfiguration
        {
            get
            {
                if (_routesConfiguration == null)
                {
                    _routesConfiguration =
                        JsonSerializer.Deserialize<Routes>(
                            File.ReadAllText(Path.Combine(Paths.Application,
#if DEBUG || DEBUG_FREE
                                    "Routes.dev.json"
#else
                                    "Routes.json"
#endif
                                ))
                        ) ?? throw new InvalidOperationException("Routes configuration could not be loaded.");
                }
                return _routesConfiguration;
            }
        }
        internal string? Username = null;
        internal string? ConfigKey = null;
        internal string? ChatKey = null;
        internal string? NewsFeatureKey = null;
        internal string? ScriptingFeatureKey = null;
        internal string? AuthToken = null;

        internal void LoadOrCreateConfiguration(string username, LoginResponse response)
        {
            if (string.IsNullOrEmpty(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));
            if (response == null)
                throw new ArgumentNullException(nameof(response), "Login response cannot be null.");

            AuthToken = response.Token;

            if (response.Membership == null)
            {
                throw new InvalidOperationException("Membership data is missing in the login response.");
            }
            if (response.Membership.Features == null || response.Membership.Features.Count == 0)
            {
                throw new InvalidOperationException("No features found in the membership response.");
            }
            foreach (var feature in response.Membership.Features)
            {
                switch ((FeatureKeyType)feature.Id)
                {
                    case FeatureKeyType.EncryptedData:
                        ConfigKey = feature.Key;
                        break;
                    case FeatureKeyType.DoyenChat:
                        ChatKey = feature.Key;
                        break;
                    case FeatureKeyType.NewsFeed:
                        NewsFeatureKey = feature.Key;
                        break;
                    case FeatureKeyType.AlgorithmScripting:
                        ScriptingFeatureKey = feature.Key;
                        break;
                }
            }

            Username = username;

            string userFolder = Path.Combine(Paths.UserData, username);
            if (!Directory.Exists(userFolder))
            {
                Directory.CreateDirectory(userFolder);
            }

            AppConfiguration =
                LoadFileWithOptionalEncryption<DoyenUserAppConfiguration>(
                    Path.Combine(userFolder, "Configuration"),
                    AppConfiguration.EncryptConfiguration
                ) ?? new DoyenUserAppConfiguration() { Username = username };

            HotkeyConfiguration =
                LoadFileWithOptionalEncryption<DoyenUserHotkeyConfiguration>(
                    Path.Combine(userFolder, "Hotkeys"),
                    AppConfiguration.EncryptConfiguration
                )
                ?? new DoyenUserHotkeyConfiguration()
                {
                    AccountHotKeys = HotkeysHelper.DefaultAccountHotKeys,
                    TraderHotKeys = HotkeysHelper.DefaultTraderHotKeys,
                    GlobalHotKeys = HotkeysHelper.DefaultGlobalHotkeys,
                };

            SymbolConfiguration =
                LoadFileWithOptionalEncryption<DoyenUserSymbolConfiguration>(
                    Path.Combine(userFolder, "SymbolConfiguration"),
                    AppConfiguration.EncryptConfiguration
                ) ?? new DoyenUserSymbolConfiguration();

            ChatConfiguration =
                LoadFileWithOptionalEncryption<DoyenChatConfiguration>(
                    Path.Combine(userFolder, "ChatConfiguration"),
                    AppConfiguration.EncryptConfiguration
                ) ?? new DoyenChatConfiguration();

            AppConfiguration.Username = username;

            TryInitializeLayoutSettings();
        }

        private void TryInitializeLayoutSettings()
        {
            if (AppConfiguration.Layout1x3 == null || AppConfiguration.ShowDockableTitles == null)
            {
                var screens = TopLevel.GetTopLevel(AppController.Instance.MainWindow)?.Screens;
                if (screens != null)
                {
                    // Get the screen where the window is currently located
                    var screen = screens.ScreenFromVisual(AppController.Instance.MainWindow!);
                    if (screen != null)
                    {
                        // screen.Bounds contains the pixel size and position
                        var width = screen.Bounds.Width;
                        var height = screen.Bounds.Height;
                        // Use width and height as needed
                        if (AppConfiguration.Layout1x3 == null)
                        {
                            AppConfiguration.Layout1x3 = width > 1920;
                        }
                        if (AppConfiguration.ShowDockableTitles == null)
                        {
                            AppConfiguration.ShowDockableTitles = height > 1080;
                        }
                    }
                }
            }
        }

        internal T? LoadFileWithOptionalEncryption<T>(string path, bool decrypt = false)
        {
            string encryptedFilePath = path + ".enc";
            string unencryptedFilePath = path + ".json";
            if (decrypt && File.Exists(encryptedFilePath))
            {
                if (ConfigKey == null)
                {
                    throw new ArgumentNullException(nameof(ConfigKey), "Config key cannot be null when loading files.");
                }
                string decryptedContent = EncryptionHelper.DecryptFileToText(encryptedFilePath, ConfigKey);
                // Special handling for string type
                if (typeof(T) == typeof(string))
                {
                    return (T)(object)decryptedContent;
                }
                return JsonSerializer.Deserialize<T>(decryptedContent)!;
            }
            else if (File.Exists(unencryptedFilePath))
            {
                string content = File.ReadAllText(unencryptedFilePath);
                return JsonSerializer.Deserialize<T>(content)!;
            }
            else
            {
                return default(T); // Return new instance if encrypted file does not exist
            }
        }

        internal void SaveConfiguration()
        {
            if (AppConfiguration == null)
                throw new InvalidOperationException($"{nameof(AppConfiguration)} is null.");
            string userFolder = Path.Combine(Paths.UserData, Username!);
            if (!Directory.Exists(userFolder))
            {
                Directory.CreateDirectory(userFolder);
            }
            SaveFileWithOptionalEncryption(
                Path.Combine(userFolder, "Configuration"),
                JsonSerializer.Serialize(AppConfiguration),
                AppConfiguration.EncryptConfiguration
            );
            SaveFileWithOptionalEncryption(
                Path.Combine(userFolder, "Hotkeys"),
                JsonSerializer.Serialize(HotkeyConfiguration),
                AppConfiguration.EncryptConfiguration
            );
            SaveFileWithOptionalEncryption(
                Path.Combine(userFolder, "SymbolConfiguration"),
                JsonSerializer.Serialize(SymbolConfiguration),
                AppConfiguration.EncryptConfiguration
            );
            SaveFileWithOptionalEncryption(
                Path.Combine(userFolder, "ChatConfiguration"),
                JsonSerializer.Serialize(ChatConfiguration),
                AppConfiguration.EncryptConfiguration
            );
        }

        internal string SaveFileWithOptionalEncryption(string path, string content, bool encrypt = false)
        {
            string encryptedFilePath = path + ".enc";
            string unencryptedFilePath = path + ".json";
            if (encrypt)
            {
                if (ConfigKey == null)
                {
                    throw new ArgumentNullException(nameof(ConfigKey), "Config key cannot be null when saving files.");
                }
                if (File.Exists(unencryptedFilePath))
                {
                    File.Delete(unencryptedFilePath);
                }
                EncryptionHelper.EncryptTextToFile(content, encryptedFilePath, ConfigKey);
                return encryptedFilePath;
            }
            else
            {
                if (File.Exists(encryptedFilePath))
                {
                    File.Delete(encryptedFilePath);
                }
                File.WriteAllText(unencryptedFilePath, content);
                return unencryptedFilePath;
            }
        }
    }
}
