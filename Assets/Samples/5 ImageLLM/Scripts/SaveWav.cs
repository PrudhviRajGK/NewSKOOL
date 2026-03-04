using System;
using System.IO;
using UnityEngine;

namespace QuestCameraKit.OpenAI
{
    /// <summary>
    /// Serialises a Unity AudioClip into a standard PCM WAV byte array
    /// suitable for sending to OpenAI Whisper as multipart form data.
    /// </summary>
    public static class SaveWav
    {
        // WAV header is always 44 bytes for PCM format
        private const int HeaderSize = 44;

        /// <summary>
        /// Converts <paramref name="clip"/> to a 16-bit PCM WAV byte array.
        /// Returns null if <paramref name="clip"/> is null.
        /// </summary>
        public static byte[] Save(string filename, AudioClip clip)
        {
            if (clip == null)
            {
                Debug.LogError("[SaveWav] AudioClip is null — cannot serialise.");
                return null;
            }

            using var ms = new MemoryStream();

            // Reserve 44 bytes for the WAV header (written last)
            for (int i = 0; i < HeaderSize; i++)
                ms.WriteByte(0);

            WriteAudioData(ms, clip);
            WriteWavHeader(ms, clip);

            return ms.ToArray();
        }

        // ──────────────────────────────────────────────────────────
        //  Private helpers
        // ──────────────────────────────────────────────────────────
        private static void WriteAudioData(MemoryStream ms, AudioClip clip)
        {
            float[] samples  = new float[clip.samples * clip.channels];
            clip.GetData(samples, 0);

            const short RescaleFactor = short.MaxValue; // 32 767

            byte[] pcmBytes = new byte[samples.Length * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                short value = (short)(Mathf.Clamp(samples[i], -1f, 1f) * RescaleFactor);
                BitConverter.GetBytes(value).CopyTo(pcmBytes, i * 2);
            }

            ms.Write(pcmBytes, 0, pcmBytes.Length);
        }

        private static void WriteWavHeader(MemoryStream ms, AudioClip clip)
        {
            long audioDataLength = ms.Length - HeaderSize;

            ms.Seek(0, SeekOrigin.Begin);

            // ChunkID
            ms.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"), 0, 4);
            // ChunkSize (file size - 8)
            ms.Write(BitConverter.GetBytes((uint)(ms.Length - 8)), 0, 4);
            // Format
            ms.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"), 0, 4);

            // Subchunk1 ID
            ms.Write(System.Text.Encoding.ASCII.GetBytes("fmt "), 0, 4);
            // Subchunk1 Size (16 for PCM)
            ms.Write(BitConverter.GetBytes(16),                   0, 4);
            // AudioFormat (1 = PCM)
            ms.Write(BitConverter.GetBytes((ushort)1),            0, 2);
            // NumChannels
            ms.Write(BitConverter.GetBytes((ushort)clip.channels),0, 2);
            // SampleRate
            ms.Write(BitConverter.GetBytes(clip.frequency),       0, 4);
            // ByteRate = SampleRate * NumChannels * BitsPerSample/8
            ms.Write(BitConverter.GetBytes(clip.frequency * clip.channels * 2), 0, 4);
            // BlockAlign = NumChannels * BitsPerSample/8
            ms.Write(BitConverter.GetBytes((ushort)(clip.channels * 2)), 0, 2);
            // BitsPerSample
            ms.Write(BitConverter.GetBytes((ushort)16),           0, 2);

            // Subchunk2 ID
            ms.Write(System.Text.Encoding.ASCII.GetBytes("data"), 0, 4);
            // Subchunk2 Size
            ms.Write(BitConverter.GetBytes((uint)audioDataLength),0, 4);
        }
    }
}