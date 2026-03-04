using System.IO;
using UnityEngine;
using System.Collections;
using UnityEngine.Networking;

namespace QuestCameraKit.OpenAI
{
    /// <summary>
    /// Receives raw MP3 bytes from TtsManager, writes them to a temp file,
    /// loads them as an AudioClip via UnityWebRequest, and plays them.
    ///
    /// The one-frame yield before Play() is intentional — it prevents
    /// a known Meta Quest audio glitch where the clip starts mid-buffer.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioPlayer : MonoBehaviour
    {
        private AudioSource _audioSource;

        // Set to false if you want to keep the cached file for debugging
        private const bool DeleteCachedFile = true;

        private void OnEnable()
        {
            if (_audioSource == null)
                _audioSource = GetComponent<AudioSource>();
        }

        private void OnValidate() => OnEnable();

        /// <summary>Entry point called by TtsManager with raw MP3 data.</summary>
        public void ProcessAudioBytes(byte[] audioData)
        {
            if (audioData == null || audioData.Length == 0)
            {
                Debug.LogError("[AudioPlayer] Received null or empty audio data.");
                return;
            }

            string filePath = Path.Combine(Application.persistentDataPath, "tts_audio.mp3");
            File.WriteAllBytes(filePath, audioData);
            Debug.Log($"[AudioPlayer] Written {audioData.Length} bytes → {filePath}");

            StartCoroutine(LoadAndPlayAudio(filePath));
        }

        private IEnumerator LoadAndPlayAudio(string filePath)
        {
            string url = "file://" + filePath;

            using UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.MPEG);
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[AudioPlayer] Failed to load audio: {www.error}");
                CleanupFile(filePath);
                yield break;
            }

            AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
            if (clip == null)
            {
                Debug.LogError("[AudioPlayer] DownloadHandlerAudioClip returned null.");
                CleanupFile(filePath);
                yield break;
            }

            _audioSource.clip = clip;

            // ⚠️ Critical: one-frame pause prevents Quest audio glitch
            yield return null;

            _audioSource.Play();
            Debug.Log($"[AudioPlayer] Playing clip ({clip.length:F1}s).");

            // Wait for playback to finish before deleting the file
            yield return new WaitForSeconds(clip.length + 0.5f);
            CleanupFile(filePath);
        }

        private void CleanupFile(string filePath)
        {
            if (DeleteCachedFile && File.Exists(filePath))
                File.Delete(filePath);
        }
    }
}