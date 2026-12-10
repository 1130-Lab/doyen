/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Interfaces;
using Serilog;

namespace CrossExchange.Doyen
{
    internal static class Paths
    {
        private static readonly ILogger _logger = Log.ForContext(typeof(Paths));

        internal static string Root =>
            EnsureDirectoryExists(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Doyen")
            );
        internal static string Logs => EnsureDirectoryExists(Path.Combine(Root, "Logs"));
        internal static string Scripts => EnsureDirectoryExists(Path.Combine(Root, "Scripts"));
        internal static string Indicators => EnsureDirectoryExists(Path.Combine(Scripts, "Indicators"));
        internal static string Algorithms => EnsureDirectoryExists(Path.Combine(Scripts, "Algorithms"));
        internal static string Chat => EnsureDirectoryExists(Path.Combine(Root, "Chat"));
        internal static string UserData => EnsureDirectoryExists(Path.Combine(Root, "UserData"));

        // - - - - - - - - -
        // User Settings
        internal static string UserSettings =>
            EnsureDirectoryExists(
                Path.Combine(
                    UserData,
                    ConfigurationController.Instance.Username
                        ?? throw new InvalidOperationException("User data directory called before username set.")
                )
            );
        internal static string Audio => EnsureDirectoryExists(Path.Combine(UserSettings, "Audio"));
        internal static string Exchanges => EnsureDirectoryExists(Path.Combine(UserSettings, "Exchanges"));
        internal static string Configuration => EnsureDirectoryExists(Path.Combine(UserSettings, "Configuration"));
        internal static string IndicatorsConfiguration =>
            EnsureDirectoryExists(Path.Combine(Configuration, "Indicators"));
        internal static string AlgorithmsConfiguration =>
            EnsureDirectoryExists(Path.Combine(Configuration, "Algorithms"));
        internal static string Layouts => EnsureDirectoryExists(Path.Combine(UserSettings, "Layouts"));
        internal static string Application => EnsureDirectoryExists(AppContext.BaseDirectory);

        // - - - - - - - - -
        // Chat Data
        internal static string ChatAvatars => EnsureDirectoryExists(Path.Combine(Chat, "Avatars"));
        internal static string ChatBadges => EnsureDirectoryExists(Path.Combine(Chat, "Badges"));
        internal static string ChatBadgesIcons => EnsureDirectoryExists(Path.Combine(Chat, "Icons"));

        // The exact path suffix that identifies the scripts folder, distinct from Configuration\Algorithms.
        private static readonly string _algorithmsScriptsSuffix = Path.Combine("Scripts", "Algorithms");

        // Function to create a directory and its parent directories if they do not exist
        internal static string EnsureDirectoryExists(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                    _logger.Debug("Created directory: {DirectoryPath}", path);

                    if (path.EndsWith("Audio"))
                    {
                        return InitializeAudioFolder(path);
                    }
                    else if (path.EndsWith(Path.Combine("Scripts", "Indicators")))
                    {
                        return InitializeIndicatorsFolder(path);
                    }
                    else if (path.EndsWith(_algorithmsScriptsSuffix)
                        && AppController.Instance.DoyenAlgorithmManager != null
                        && AppController.Instance.DoyenAlgorithmManager is not NullAlgorithmManager)
                    {
                        return InitializeAlgorithmsFolder(path);
                    }
                }
                return path;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to ensure directory exists: {DirectoryPath}", path);
                throw;
            }
        }

        internal static void EnsureAlgorithmScriptsCopied()
        {
            _logger.Debug("Ensuring algorithm scripts are copied to: {Path}", Algorithms);
            InitializeAlgorithmsFolder(Algorithms);
        }

        private static string InitializeAudioFolder(string path)
        {
            _logger.Information("Setting up audio directory and copying default sound files");
            string sfxFolder = Path.Combine(Application, "Assets", "SFX");

            if (!Directory.Exists(sfxFolder))
            {
                _logger.Warning("SFX source folder not found: {SfxFolder}", sfxFolder);
                return path;
            }

            List<string> audio = Directory.GetFiles(sfxFolder).Where(t => t.EndsWith(".wav")).ToList();
            _logger.Debug("Found {AudioFileCount} audio files to copy", audio.Count);

            foreach (string file in audio)
            {
                string fileName = Path.GetFileName(file);
                string destPath = Path.Combine(Audio, fileName);
                if (!File.Exists(destPath))
                {
                    File.Copy(file, destPath);
                    _logger.Debug("Copied audio file: {FileName}", fileName);
                }
            }
            return path;
        }

        private static string InitializeIndicatorsFolder(string path)
        {
            _logger.Information("Setting up indicators directory and copying default indicator files");
            string indicatorsFolder = Path.Combine(Application, "Assets", "Indicators");

            if (!Directory.Exists(indicatorsFolder))
            {
                _logger.Warning("Indicators source folder not found: {IndicatorsFolder}", indicatorsFolder);
                return path;
            }

            List<string> indicators = Directory.GetFiles(indicatorsFolder).Where(t => t.EndsWith(".py")).ToList();
            _logger.Debug("Found {IndicatorFileCount} indicator files to copy", indicators.Count);

            foreach (string file in indicators)
            {
                string fileName = Path.GetFileName(file);
                string destPath = Path.Combine(Indicators, fileName);
                if (!File.Exists(destPath))
                {
                    File.Copy(file, destPath);
                    _logger.Debug("Copied indicator file: {FileName}", fileName);
                }
            }
            return path;
        }

        private static string InitializeAlgorithmsFolder(string path)
        {
            _logger.Information("Setting up algorithms directory and copying default algorithm files");
            string algorithmsFolder = Path.Combine(Application, "Assets", "Algorithms");

            if (!Directory.Exists(algorithmsFolder))
            {
                _logger.Warning("Algorithms source folder not found: {AlgorithmsFolder}", algorithmsFolder);
                return path;
            }

            List<string> algorithms = Directory.GetFiles(algorithmsFolder).Where(t => t.EndsWith(".py")).ToList();
            _logger.Debug("Found {AlgorithmFileCount} algorithm files to copy", algorithms.Count);

            foreach (string file in algorithms)
            {
                string fileName = Path.GetFileName(file);
                string destPath = Path.Combine(Algorithms, fileName);
                if (!File.Exists(destPath))
                {
                    File.Copy(file, destPath);
                    _logger.Debug("Copied algorithm file: {FileName}", fileName);
                }
            }
            return path;
        }
    }
}
