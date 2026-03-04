using System.Collections;
using System.Linq;
using Meta.XR;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Video;

namespace QuestCameraKit.OpenAI
{
    /// <summary>
    /// Central routing hub for voice commands received from SttManager.
    ///
    /// Flow:
    ///   Microphone → SttManager (Whisper) → OnTranscriptionReceived
    ///       → "show video" / "generate video" → PlayVideoAfterDelay
    ///       → anything else                   → CaptureAndSendImage (Nova vision)
    /// </summary>
    public class VoiceCommandHandler : MonoBehaviour
    {
        // ──────────────────────────────────────────────────────────
        //  Inspector Fields
        // ──────────────────────────────────────────────────────────
        [Header("Passthrough / Vision")]
        [SerializeField] private PassthroughCameraAccess cameraAccess;
        [SerializeField] private ImageNovaConnector      imageConnector;

        [Header("Editor / Fallback Image")]
        [Tooltip("Drag a test image here for Play-mode testing without a Quest device.")]
        [SerializeField] private Texture2D dummyImage;

        [Header("Video Playback")]
        [SerializeField] private SimpleMRVideoPlayer videoPlayer;
        [SerializeField] private VideoClip           newtonSecondLawClip;

        [Header("TTS")]
        [SerializeField] private TtsManager ttsManager;

        [Header("Video Trigger Settings")]
        [Tooltip("How many seconds to wait after TTS starts before playing the video.")]
        [SerializeField] private float videoDelayAfterTts = 5f;

        // ──────────────────────────────────────────────────────────
        //  Private
        // ──────────────────────────────────────────────────────────
        private SttManager _sttManager;

        /// <summary>
        /// Keywords that trigger video playback.
        /// ALL keywords must appear in the command for it to match
        /// (prevents false positives like "What generates electricity?").
        /// </summary>
        private static readonly string[][] VideoTriggerPhrases =
        {
            new[] { "show",     "video"    },
            new[] { "generate", "video"    },
            new[] { "play",     "video"    },
            new[] { "show",     "newton"   },
            new[] { "play",     "newton"   },
            new[] { "generate", "newton"   },
            new[] { "second",   "law"      },   // "explain second law"
        };

        // ──────────────────────────────────────────────────────────
        //  Lifecycle
        // ──────────────────────────────────────────────────────────
        private void Awake()
        {
            _sttManager = FindFirstObjectByType<SttManager>();

            if (_sttManager == null)
            {
                Debug.LogError("[VCH] SttManager not found in scene.");
                return;
            }

            if (!videoPlayer)
                Debug.LogWarning("[VCH] SimpleMRVideoPlayer not assigned — video commands will fail.");

            _sttManager.OnTranscriptionComplete += OnTranscriptionReceived;
        }

        private void OnDestroy()
        {
            if (_sttManager != null)
                _sttManager.OnTranscriptionComplete -= OnTranscriptionReceived;
        }

        // ──────────────────────────────────────────────────────────
        //  Command Routing
        // ──────────────────────────────────────────────────────────
        private void OnTranscriptionReceived(string transcription)
        {
            if (string.IsNullOrWhiteSpace(transcription))
            {
                Debug.LogWarning("[VCH] Empty transcription — ignoring.");
                return;
            }

            string lower = transcription.ToLowerInvariant();
            Debug.Log($"[VCH] Routing command: \"{transcription}\"");

            if (IsVideoCommand(lower))
            {
                HandleVideoCommand();
                return;
            }

            // Default: send passthrough frame + question to Nova
            StartCoroutine(CaptureAndSendImage(transcription));
        }

        // ──────────────────────────────────────────────────────────
        //  Video Command
        // ──────────────────────────────────────────────────────────
        private bool IsVideoCommand(string lower)
        {
            foreach (var phraseGroup in VideoTriggerPhrases)
            {
                if (phraseGroup.All(word => lower.Contains(word)))
                    return true;
            }
            return false;
        }

        private void HandleVideoCommand()
        {
            string intro =
                "Here is a video on Newton's second law of motion. " +
                "Force equals mass times acceleration. I hope this helps!";

            if (ttsManager != null)
                ttsManager.SynthesizeAndPlay(intro);

            StartCoroutine(PlayVideoAfterDelay(videoDelayAfterTts));
        }

        private IEnumerator PlayVideoAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);

            if (videoPlayer != null && newtonSecondLawClip != null)
            {
                videoPlayer.PlayVideo(newtonSecondLawClip);
                Debug.Log("[VCH] Video playback started.");
            }
            else
            {
                Debug.LogError("[VCH] VideoPlayer or VideoClip missing — cannot play.");
            }
        }

        // ──────────────────────────────────────────────────────────
        //  Vision Pipeline
        // ──────────────────────────────────────────────────────────
        private IEnumerator CaptureAndSendImage(string transcription)
        {
            Texture2D frame;

            PassthroughCameraAccess access = null;
            bool isOnDevice = !Application.isEditor
                              && TryResolveCameraAccess(out access)
                              && access.IsPlaying;

            if (isOnDevice)
            {
                // Wait for passthrough to settle, then grab frame at end-of-frame
                yield return new WaitForSeconds(0.5f);
                yield return new WaitForEndOfFrame();
                frame = CapturePassthroughFrame(access) ?? GetFallbackTexture();
            }
            else
            {
                // Editor or no camera — use dummy / grey fallback
                frame = dummyImage != null ? dummyImage : GetFallbackTexture();
            }

            if (imageConnector != null)
            {
                Debug.Log($"[VCH] Sending frame to Nova with command: \"{transcription}\"");
                imageConnector.SendImage(frame, transcription);
            }
            else
            {
                Debug.LogError("[VCH] ImageNovaConnector not assigned.");
            }
        }

        // ──────────────────────────────────────────────────────────
        //  Camera / Texture Helpers
        // ──────────────────────────────────────────────────────────
        private bool TryResolveCameraAccess(out PassthroughCameraAccess access)
        {
            access = cameraAccess
                ? cameraAccess
                : FindAnyObjectByType<PassthroughCameraAccess>(FindObjectsInactive.Include);

            cameraAccess = access;
            return access != null;
        }

        private Texture2D CapturePassthroughFrame(PassthroughCameraAccess access)
        {
            Vector2Int res = access.CurrentResolution;
            if (res == Vector2Int.zero)
            {
                Debug.LogWarning("[VCH] Camera resolution is zero — using fallback.");
                return null;
            }

            NativeArray<Color32> colors = access.GetColors();
            if (!colors.IsCreated)
            {
                Debug.LogWarning("[VCH] GetColors() returned uninitialized array — using fallback.");
                return null;
            }

            var tex = new Texture2D(res.x, res.y, TextureFormat.RGBA32, false);
            tex.SetPixelData(colors, 0);
            tex.Apply();
            return tex;
        }

        private static Texture2D GetFallbackTexture()
        {
            var tex = new Texture2D(512, 512, TextureFormat.RGB24, false);
            tex.SetPixels(Enumerable.Repeat(Color.gray, 512 * 512).ToArray());
            tex.Apply();
            return tex;
        }
    }
}