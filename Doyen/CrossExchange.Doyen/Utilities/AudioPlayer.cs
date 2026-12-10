/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Doyen.Controllers;
using NAudio.Wave;
using System;

namespace CrossExchange.Doyen.Utilities
{
    internal class AudioPlayer : IDisposable
    {
        private IWavePlayer? waveOut;
        private AudioFileReader? audioFileReader;
        private string? _filePath;

        internal AudioPlayer()
        {

        }

        internal AudioPlayer(string filePath)
        {
            _filePath = filePath;
        }

        internal void Load(string filePath)
        {
            _filePath = filePath;
            audioFileReader = new AudioFileReader(filePath) { Volume = ConfigurationController.Instance.AppConfiguration.SoundVolume };
            waveOut = new WaveOutEvent();
            waveOut.Init(audioFileReader);
        }

        internal void Load()
        {
            if(string.IsNullOrEmpty(_filePath)) throw new InvalidOperationException("File path is not set.");
            Load(_filePath);
        }

        internal void Play()
        {
            Load();
            if (waveOut == null) throw new InvalidOperationException("Audio player is not initialized."); 
            waveOut.Play();
        }

        internal void Stop()
        {
            if (waveOut == null) throw new InvalidOperationException("Audio player is not initialized.");
            waveOut.Stop();
        }

        public void Dispose()
        {
            audioFileReader?.Dispose();
            waveOut?.Dispose();
            audioFileReader = null;
            waveOut = null;
        }
    }
}
