using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Threading.Tasks;
using UnityEngine.Networking;
using System.Collections.Generic;

namespace QuestCameraKit.OpenAI
{
    /// <summary>
    /// Records microphone audio, sends it to OpenAI Whisper for transcription,
    /// then forwards the result to registered listeners (e.g. VoiceCommandHandler).
    /// </summary>
    public class SttManager : MonoBehaviour
    {
        // ──────────────────────────────────────────────────────────
        //  Events
        // ──────────────────────────────────────────────────────────
        /// <summary>Fired with the transcribed text when STT completes successfully.</summary>
        public event Action<string> OnTranscriptionComplete;

        // ──────────────────────────────────────────────────────────
        //  Inspector Fields
        // ──────────────────────────────────────────────────────────
        [Header("API Keys")]
        [Tooltip("Your OpenAI API key (sk-...) used ONLY for Whisper STT.")]
        [SerializeField] private string openAiApiKey = "YOUR_OPENAI_API_KEY";

        [Header("STT Settings")]
        [SerializeField] private int    recordingMaximum = 7;   // seconds
        [SerializeField] private string whisperLanguage  = "en"; // hint speeds up transcription

        [Header("Canvas Settings")]
        [SerializeField] private bool useCanvas = true;

        [Header("UI Components (Optional)")]
        [SerializeField] private Button   recordButton;
        [SerializeField] private Text     transcriptionText;
        [SerializeField] private Dropdown microphoneDropdown;

        [Header("Events")]
        public UnityEvent onRequestStarted;
        public UnityEvent onRequestSent;

        // ──────────────────────────────────────────────────────────
        //  Private State
        // ──────────────────────────────────────────────────────────
        private const string FileName   = "output.wav";
        private const string WhisperUrl = "https://api.openai.com/v1/audio/transcriptions";

        private AudioClip _clip;
        private bool      _isRecording;
        private float     _recordingTimer;

        // ──────────────────────────────────────────────────────────
        //  Lifecycle
        // ──────────────────────────────────────────────────────────
        private void Start()
        {
            ValidateApiKey();
            SetupUI();
        }

        private void Update()
        {
            // Auto-stop recording after maximum duration
            if (_isRecording)
            {
                _recordingTimer += Time.deltaTime;
                if (_recordingTimer >= recordingMaximum)
                    EndRecording();
            }

            // Quest controller shortcut: Start button toggles recording
            if (OVRInput.GetDown(OVRInput.Button.Start))
                ToggleRecording();
        }

        // ──────────────────────────────────────────────────────────
        //  Public API
        // ──────────────────────────────────────────────────────────
        public void ToggleRecording()
        {
            if (_isRecording) EndRecording();
            else              StartRecording();
        }

        // ──────────────────────────────────────────────────────────
        //  Recording
        // ──────────────────────────────────────────────────────────
        private void StartRecording()
        {
            onRequestStarted?.Invoke();
            _isRecording    = true;
            _recordingTimer = 0f;

            SetStatusText("Recording…");

            string mic = ResolveMicrophone();
            if (mic == null)
            {
                LogError("No microphone found!");
                SetStatusText("No microphone found.");
                _isRecording = false;
                return;
            }

            _clip = Microphone.Start(mic, false, recordingMaximum, 44100);

            if (_clip == null)
            {
                LogError("Failed to start microphone recording.");
                SetStatusText("Microphone failed.");
                _isRecording = false;
                RestoreButton();
            }
        }

        private async void EndRecording()
        {
            if (!_isRecording) return;

            onRequestSent?.Invoke();
            _isRecording = false;

            SetStatusText("Processing…");
            Microphone.End(null);

            if (_clip == null)
            {
                LogError("AudioClip is null after recording.");
                SetStatusText("Recording failed.");
                RestoreButton();
                return;
            }

            byte[] audioData = SaveWav.Save(FileName, _clip);
            if (audioData == null || audioData.Length == 0)
            {
                LogError("WAV serialisation produced empty data.");
                SetStatusText("Audio save failed.");
                RestoreButton();
                return;
            }

            string transcription = await TranscribeWithWhisper(audioData);

            SetStatusText(transcription);
            RestoreButton();

            if (!transcription.StartsWith("Error"))
                OnTranscriptionComplete?.Invoke(transcription);
            else
                Debug.LogWarning($"[STT] Whisper returned error, not forwarding: {transcription}");
        }

        // ──────────────────────────────────────────────────────────
        //  Whisper API
        // ──────────────────────────────────────────────────────────
        private async Task<string> TranscribeWithWhisper(byte[] audioData)
        {
            using var request = new UnityWebRequest(WhisperUrl, UnityWebRequest.kHttpVerbPOST);

            // IMPORTANT: openAiApiKey is separate from novaApiKey
            request.SetRequestHeader("Authorization", "Bearer " + openAiApiKey);

            var formData = new List<IMultipartFormSection>
            {
                new MultipartFormFileSection("file",     audioData, FileName, "audio/wav"),
                new MultipartFormDataSection("model",    "whisper-1"),
                new MultipartFormDataSection("language", whisperLanguage)
            };

            byte[] boundary      = UnityWebRequest.GenerateBoundary();
            byte[] formDataBytes = UnityWebRequest.SerializeFormSections(formData, boundary);

            request.uploadHandler   = new UploadHandlerRaw(formDataBytes);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader(
                "Content-Type",
                "multipart/form-data; boundary=" + System.Text.Encoding.UTF8.GetString(boundary));
            request.timeout = 30;

            await request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.ConnectionError ||
                request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError($"[STT] Whisper API error: {request.error}\n{request.downloadHandler?.text}");
                return "Error: " + request.downloadHandler?.text;
            }

            // Whisper returns {"text":"..."}
            var json = OVRSimpleJSON.JSON.Parse(request.downloadHandler.text);
            string text = json["text"].Value;

            if (string.IsNullOrWhiteSpace(text))
            {
                Debug.LogWarning("[STT] Whisper returned empty transcription.");
                return "Error: empty transcription";
            }

            Debug.Log($"[STT] Transcription: {text}");
            return text.Trim();
        }

        // ──────────────────────────────────────────────────────────
        //  Helpers
        // ──────────────────────────────────────────────────────────
        private string ResolveMicrophone()
        {
            string[] devices = Microphone.devices;
            if (devices == null || devices.Length == 0) return null;

            if (useCanvas && microphoneDropdown != null && microphoneDropdown.options.Count > 0)
            {
                int idx = PlayerPrefs.GetInt("user-mic-device-index", 0);
                if (idx < devices.Length)
                {
                    string preferred = microphoneDropdown.options[idx].text;
                    if (devices.Contains(preferred)) return preferred;
                }
            }

            return devices[0];
        }

        private void SetupUI()
        {
            if (!useCanvas) return;

            if (microphoneDropdown != null)
            {
                microphoneDropdown.options.Clear();
                foreach (string device in Microphone.devices)
                    microphoneDropdown.options.Add(new Dropdown.OptionData(device));

                microphoneDropdown.onValueChanged.AddListener(
                    idx => PlayerPrefs.SetInt("user-mic-device-index", idx));
            }

            if (recordButton != null)
                recordButton.onClick.AddListener(ToggleRecording);
        }

        private void SetStatusText(string msg)
        {
            if (useCanvas && transcriptionText != null)
                transcriptionText.text = msg;
        }

        private void RestoreButton()
        {
            if (useCanvas && recordButton != null)
                recordButton.interactable = true;
        }

        private void ValidateApiKey()
        {
            if (openAiApiKey == "YOUR_OPENAI_API_KEY" || string.IsNullOrEmpty(openAiApiKey))
                Debug.LogError("[STT] OpenAI API key not set on SttManager! Whisper will fail.");
        }

        private void LogError(string msg) => Debug.LogError($"[STT] {msg}");
    }
}