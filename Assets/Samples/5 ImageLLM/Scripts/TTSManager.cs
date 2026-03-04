using System;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

namespace QuestCameraKit.OpenAI
{
    /// <summary>
    /// Converts text to speech using the OpenAI TTS API (tts-1 model)
    /// and plays it through the AudioPlayer component.
    ///
    /// Previously this class was a stub that only Debug.Log'd — now it
    /// actually synthesises and plays spoken audio on Quest.
    /// </summary>
    [RequireComponent(typeof(AudioPlayer))]
    public class TtsManager : MonoBehaviour
    {
        // ──────────────────────────────────────────────────────────
        //  Inspector Fields
        // ──────────────────────────────────────────────────────────
        [Header("API Key")]
        [Tooltip("OpenAI API key (sk-...) — same one used by SttManager.")]
        [SerializeField] private string openAiApiKey = "YOUR_OPENAI_API_KEY";

        [Header("TTS Settings")]
        [Tooltip("OpenAI TTS voice. Options: alloy | echo | fable | onyx | nova | shimmer")]
        [SerializeField] private string voice = "nova";

        [Tooltip("Model: tts-1 (faster, good quality) or tts-1-hd (higher quality, slower)")]
        [SerializeField] private string model = "tts-1";

        [Tooltip("Playback speed multiplier (0.25 – 4.0). 1.0 is normal.")]
        [Range(0.25f, 4.0f)]
        [SerializeField] private float speed = 1.0f;

        // ──────────────────────────────────────────────────────────
        //  Private
        // ──────────────────────────────────────────────────────────
        private const string TtsUrl = "https://api.openai.com/v1/audio/speech";

        private AudioPlayer _audioPlayer;
        private bool        _isSpeaking;

        // ──────────────────────────────────────────────────────────
        //  Lifecycle
        // ──────────────────────────────────────────────────────────
        private void Awake()
        {
            _audioPlayer = GetComponent<AudioPlayer>();

            if (_audioPlayer == null)
                Debug.LogError("[TTS] AudioPlayer component not found on this GameObject.");

            ValidateApiKey();
        }

        // ──────────────────────────────────────────────────────────
        //  Public API
        // ──────────────────────────────────────────────────────────
        /// <summary>
        /// Synthesises <paramref name="text"/> as speech and plays it.
        /// Queues if already speaking — or you can call StopSpeaking() first.
        /// </summary>
        public void SynthesizeAndPlay(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                Debug.LogWarning("[TTS] SynthesizeAndPlay called with empty text.");
                return;
            }

            if (_isSpeaking)
            {
                Debug.Log("[TTS] Already speaking — stopping previous audio.");
                StopAllCoroutines();
                _isSpeaking = false;
            }

            StartCoroutine(RequestAndPlaySpeech(text));
        }

        public void StopSpeaking()
        {
            StopAllCoroutines();
            _isSpeaking = false;
        }

        // ──────────────────────────────────────────────────────────
        //  TTS Request
        // ──────────────────────────────────────────────────────────
        private IEnumerator RequestAndPlaySpeech(string text)
        {
            _isSpeaking = true;

            // Build JSON payload
            string safeText = EscapeJson(text);
            string payload  =
                "{"
                + $"\"model\":\"{model}\","
                + $"\"input\":\"{safeText}\","
                + $"\"voice\":\"{voice}\","
                + $"\"speed\":{speed.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)},"
                + "\"response_format\":\"mp3\""
                + "}";

            using var request = new UnityWebRequest(TtsUrl, "POST");
            request.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type",  "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + openAiApiKey);
            request.timeout = 30;

            Debug.Log($"[TTS] Requesting speech for: \"{text.Substring(0, Math.Min(60, text.Length))}…\"");
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.ConnectionError ||
                request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError($"[TTS] API error: {request.error}\n{request.downloadHandler?.text}");
                _isSpeaking = false;
                yield break;
            }

            byte[] audioBytes = request.downloadHandler.data;
            if (audioBytes == null || audioBytes.Length == 0)
            {
                Debug.LogError("[TTS] Received empty audio data.");
                _isSpeaking = false;
                yield break;
            }

            Debug.Log($"[TTS] Received {audioBytes.Length} bytes of audio.");

            if (_audioPlayer != null)
                _audioPlayer.ProcessAudioBytes(audioBytes);

            _isSpeaking = false;
        }

        // ──────────────────────────────────────────────────────────
        //  Helpers
        // ──────────────────────────────────────────────────────────
        private static string EscapeJson(string s)
        {
            if (s == null) return string.Empty;
            var sb = new StringBuilder(s.Length + 8);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"':  sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b");  break;
                    case '\f': sb.Append("\\f");  break;
                    case '\n': sb.Append("\\n");  break;
                    case '\r': sb.Append("\\r");  break;
                    case '\t': sb.Append("\\t");  break;
                    default:
                        if (c < 0x20) sb.Append($"\\u{(int)c:x4}");
                        else          sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        private void ValidateApiKey()
        {
            if (openAiApiKey == "YOUR_OPENAI_API_KEY" || string.IsNullOrEmpty(openAiApiKey))
                Debug.LogError("[TTS] OpenAI API key not set on TtsManager! Speech synthesis will fail.");
        }
    }
}