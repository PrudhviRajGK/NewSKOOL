using System;
using System.Text;
using UnityEngine;
using OVRSimpleJSON;
using UnityEngine.Events;
using System.Collections;
using UnityEngine.Networking;
using System.Collections.Generic;

namespace QuestCameraKit.OpenAI
{
    public enum NovaModel
    {
        Nova2Lite,
        NovaLite,
        NovaPro
    }

    public static class NovaModelExtensions
    {
        public static string ToModelString(this NovaModel model)
        {
            return model switch
            {
                NovaModel.Nova2Lite  => "nova-2-lite-v1",
                NovaModel.NovaLite   => "nova-lite-v1",
                NovaModel.NovaPro    => "nova-pro-v1",
                _                    => "nova-2-lite-v1"
            };
        }
    }

    public class ImageNovaConnector : MonoBehaviour
    {
        // ──────────────────────────────────────────────────────────
        //  Inspector Fields
        // ──────────────────────────────────────────────────────────
        [Header("Nova API")]
        public string novaApiKey = "YOUR_NOVA_API_KEY";

        [SerializeField] private NovaModel selectedModel = NovaModel.Nova2Lite;

        [TextArea(3, 8)]
        [SerializeField] private string instructions =
            "You are an intelligent AR educational assistant running inside a Meta Quest headset. " +
            "The user is looking at a real-world scene through a passthrough camera. " +
            "Answer questions concisely (2-4 sentences max) and in plain spoken English. " +
            "Do not use markdown, bullet points, or formatting — your response will be read aloud.";

        [Header("Dependencies")]
        [SerializeField] private TtsManager  ttsManager;
        [SerializeField] private SttManager  sttManager;

        [Header("Events")]
        public UnityEvent<string> onResponseReceived;

        [Header("Processing Sound (optional)")]
        [SerializeField] private AudioSource processingAudioSource;

        // ──────────────────────────────────────────────────────────
        //  Constants
        // ──────────────────────────────────────────────────────────
        private const string NovaEndpoint = "https://api.nova.amazon.com/v1/chat/completions";
        private const int    MaxTokens    = 1024;   // raised from 300 — prevents cut-off answers
        private const int    ImageSize    = 512;

        // ──────────────────────────────────────────────────────────
        //  Lifecycle
        // ──────────────────────────────────────────────────────────
        private void Awake()
        {
            if (sttManager != null)
                sttManager.onRequestSent.AddListener(StartProcessingSound);

            onResponseReceived.AddListener((_) => StopProcessingSound());
        }

        // ──────────────────────────────────────────────────────────
        //  Public API
        // ──────────────────────────────────────────────────────────
        /// <summary>Call this to send a passthrough frame + voice command to Nova.</summary>
        public void SendImage(Texture2D image, string command)
        {
            StartCoroutine(SendNovaRequest(image, command));
        }

        // ──────────────────────────────────────────────────────────
        //  Nova Request
        // ──────────────────────────────────────────────────────────
        private IEnumerator SendNovaRequest(Texture2D image, string command)
        {
            // --- Build base64 image ---
            string base64Image = string.Empty;
            if (image != null)
            {
                Texture2D processed = ResizeTexture(image, ImageSize, ImageSize);
                byte[]    bytes     = processed.EncodeToJPG(85);
                base64Image = Convert.ToBase64String(bytes);
            }

            // --- Build content array ---
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(instructions))
                parts.Add($"{{\"type\":\"text\",\"text\":{JsonString(instructions)}}}");

            if (!string.IsNullOrWhiteSpace(command))
                parts.Add($"{{\"type\":\"text\",\"text\":{JsonString(command)}}}");

            if (!string.IsNullOrEmpty(base64Image))
                parts.Add(
                    $"{{\"type\":\"image_url\",\"image_url\":{{\"url\":\"data:image/jpeg;base64,{base64Image}\"}}}}");

            string contentJson = string.Join(",", parts);

            // --- Build full payload ---
            string payload =
                "{"
                + $"\"model\":{JsonString(selectedModel.ToModelString())},"
                + "\"messages\":["
                +   "{"
                +     "\"role\":\"user\","
                +     $"\"content\":[{contentJson}]"
                +   "}"
                + "],"
                + $"\"max_tokens\":{MaxTokens},"
                + "\"temperature\":0.7"
                + "}";

            // --- Send request ---
            using var request = new UnityWebRequest(NovaEndpoint, "POST");
            request.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + novaApiKey);
            request.timeout = 30;

            StartProcessingSound();
            yield return request.SendWebRequest();
            StopProcessingSound();

            // --- Handle errors ---
            if (request.result == UnityWebRequest.Result.ConnectionError ||
                request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError($"[Nova] Request failed: {request.error}\n{request.downloadHandler?.text}");
                onResponseReceived?.Invoke("Sorry, I couldn't connect to the AI service. Please try again.");
                yield break;
            }

            // --- Parse response ---
            string raw = request.downloadHandler.text;
            Debug.Log($"[Nova] Raw response: {raw}");

            var jsonResponse = JSON.Parse(raw);

            // Check for API-level error
            if (jsonResponse["error"] != null && !string.IsNullOrEmpty(jsonResponse["error"]["message"].Value))
            {
                string apiError = jsonResponse["error"]["message"].Value;
                Debug.LogError($"[Nova] API error: {apiError}");
                onResponseReceived?.Invoke("The AI returned an error. Please try again.");
                yield break;
            }

            string response = jsonResponse["choices"][0]["message"]["content"].Value;

            if (string.IsNullOrEmpty(response))
            {
                Debug.LogWarning("[Nova] Empty response received.");
                response = "I didn't get a response. Please try again.";
            }

            Debug.Log($"[Nova] Response: {response}");
            onResponseReceived?.Invoke(response);

            if (ttsManager != null)
                ttsManager.SynthesizeAndPlay(response);
        }

        // ──────────────────────────────────────────────────────────
        //  Processing Sound
        // ──────────────────────────────────────────────────────────
        private void StartProcessingSound()
        {
            if (processingAudioSource == null || processingAudioSource.isPlaying) return;
            processingAudioSource.loop = true;
            processingAudioSource.Play();
        }

        private void StopProcessingSound()
        {
            if (processingAudioSource != null && processingAudioSource.isPlaying)
                processingAudioSource.Stop();
        }

        // ──────────────────────────────────────────────────────────
        //  Helpers
        // ──────────────────────────────────────────────────────────
        /// <summary>
        /// Properly serialises a C# string as a JSON string literal,
        /// escaping ALL special characters per RFC 8259.
        /// </summary>
        private static string JsonString(string s)
        {
            if (s == null) return "null";

            var sb = new StringBuilder(s.Length + 8);
            sb.Append('"');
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
                        if (c < 0x20)
                            sb.Append($"\\u{(int)c:x4}");
                        else
                            sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        private Texture2D ResizeTexture(Texture2D source, int w, int h)
        {
            var rt   = RenderTexture.GetTemporary(w, h);
            Graphics.Blit(source, rt);

            var prev = RenderTexture.active;
            RenderTexture.active = rt;

            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }
    }
}