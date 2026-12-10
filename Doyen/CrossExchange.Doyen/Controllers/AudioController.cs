using System;
using System.Collections.Generic;
using System.IO;
using CrossExchange.Doyen.Utilities;

namespace CrossExchange.Doyen.Controllers
{
    internal class AudioController
    {
        private static AudioController? _instance = new Lazy<AudioController>(() => new AudioController()).Value;
        internal static AudioController Instance => _instance ??= new AudioController();

        internal List<string> ActivitySoundFileNames = new List<string>()
        {
            "None",
            "Classic",
            "Fantasy",
            "HiTech",
            "Online"
        };

        internal Dictionary<string, AudioPlayer?> SoundFiles { get; } = new Dictionary<string, AudioPlayer?>()
        {
            { "None", null },
            { "Classic", new AudioPlayer(Path.Combine(Paths.Audio, "Classic.wav")) },
            { "Fantasy", new AudioPlayer(Path.Combine(Paths.Audio, "Fantasy.wav")) },
            { "HiTech",  new AudioPlayer(Path.Combine(Paths.Audio, "HiTech.wav"))  },
            { "Online",  new AudioPlayer(Path.Combine(Paths.Audio, "Online.wav"))  },
            { "Message", new AudioPlayer(Path.Combine(Paths.Audio, "Message.wav")) },
            { "Error", new AudioPlayer(Path.Combine(Paths.Audio, "Error.wav")) },
            { "Warning", new AudioPlayer(Path.Combine(Paths.Audio, "Warning.wav")) }
        };

        internal void Play(string? soundName)
        {
            if(soundName == null || soundName == "None")
            {
                return;
            }
            if (SoundFiles.TryGetValue(soundName, out AudioPlayer? soundFile))
            {
                if (soundFile == null) return;
                soundFile?.Play();
            }
            else
            {
                throw new ArgumentException($"Sound file '{soundName}' not found.");
            }
        }
    }
}
