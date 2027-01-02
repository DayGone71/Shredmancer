using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Shredmancer.Songs
{
    // Reads a 16-bit WAV file into a clip.
    public static class WavFile
    {
        // Throws a FormatException for any other kind of file.
        public static AudioClip Read(string path) => ToClip(File.ReadAllBytes(path), Path.GetFileNameWithoutExtension(path));

        static AudioClip ToClip(byte[] file, string name)
        {
            if (file.Length < 12 || Encoding.ASCII.GetString(file, 0, 4) != "RIFF" || Encoding.ASCII.GetString(file, 8, 4) != "WAVE") throw new FormatException("it isn't a WAV file");
            int channels = 0, rate = 0;
            for (int at = 12; at + 8 <= file.Length;)
            {
                string kind = Encoding.ASCII.GetString(file, at, 4);
                int size = BitConverter.ToInt32(file, at + 4);
                at += 8;
                if (size < 0 || size > file.Length - at) size = file.Length - at; // some programs don't fill it in
                if (kind == "fmt ")
                {
                    if (size < 16 || BitConverter.ToInt16(file, at + 14) != 16) throw new FormatException("it has to be 16-bit");
                    channels = BitConverter.ToInt16(file, at + 2);
                    rate = BitConverter.ToInt32(file, at + 4);
                }
                else if (kind == "data" && channels > 0)
                {
                    var samples = new float[size / 2 / channels * channels];
                    if (samples.Length == 0) break;
                    for (int i = 0; i < samples.Length; i++) samples[i] = BitConverter.ToInt16(file, at + i * 2) / 32768f;
                    AudioClip clip = AudioClip.Create(name, samples.Length / channels, channels, rate, false);
                    clip.SetData(samples, 0);
                    return clip;
                }
                at += size + size % 2;
            }
            throw new FormatException("there's no sound in it");
        }
    }
}
