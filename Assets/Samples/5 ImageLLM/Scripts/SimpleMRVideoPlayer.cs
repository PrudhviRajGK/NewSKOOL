using UnityEngine;
using UnityEngine.Video;

public class SimpleMRVideoPlayer : MonoBehaviour
{
    [Header("Screen Placement")]
    public float distanceFromUser = 2.5f;
    public Vector2 screenSize = new Vector2(12f, 6.75f);
    
    [Header("XR Camera (Required)")]
    [SerializeField] private Camera xrCamera;
    
    [Header("Video Settings")]
    [Tooltip("How the video should fit within the screen")]
    public VideoAspectRatio aspectRatio = VideoAspectRatio.FitInside;
    
    private GameObject screen;
    private VideoPlayer videoPlayer;
    private Material videoMaterial;
    
    // =====================================================
    // INITIALIZATION
    // =====================================================
    private void Awake()
    {
        // Fallback: Auto-find camera if not assigned
        if (xrCamera == null)
        {
            xrCamera = Camera.main ?? FindObjectOfType<Camera>();
            if (xrCamera != null)
            {
                Debug.LogWarning("⚠️ XR Camera auto-assigned. For best results, assign manually in Inspector.");
            }
        }
    }
    
    // =====================================================
    // VALIDATION (RUN THIS IN EDITOR)
    // =====================================================
    private void OnValidate()
    {
        if (xrCamera != null)
        {
            int cameraLayer = xrCamera.gameObject.layer;
            string layerName = LayerMask.LayerToName(cameraLayer);
            
            // Check if camera's culling mask includes its own layer
            bool rendersOwnLayer = (xrCamera.cullingMask & (1 << cameraLayer)) != 0;
            
            if (!rendersOwnLayer)
            {
                Debug.LogWarning($"⚠️ XR Camera on layer '{layerName}' but culling mask doesn't include it! Set Culling Mask to 'Everything' or include '{layerName}'");
            }
            else
            {
                Debug.Log($"✅ XR Camera setup looks correct. Layer: {layerName}, Culling Mask includes it.");
            }
        }
    }
    
    // =====================================================
    // PUBLIC ENTRY
    // =====================================================
    public void PlayVideo(VideoClip clip)
    {
        if (clip == null)
        {
            Debug.LogError("❌ VideoClip is null");
            return;
        }
        
        if (xrCamera == null)
        {
            Debug.LogError("❌ XR Camera not found! Make sure a camera exists in the scene.");
            return;
        }
        
        Cleanup();
        CreateScreen();
        SetupVideoPlayer(clip);
        PlaceInFrontOfUser();
        
        // Prepare before playing (Quest best practice)
        videoPlayer.prepareCompleted -= OnVideoPrepared;
        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.errorReceived -= OnVideoError;
        videoPlayer.errorReceived += OnVideoError;
        videoPlayer.Prepare();
    }
    
    // =====================================================
    // VIDEO CALLBACKS
    // =====================================================
    private void OnVideoPrepared(VideoPlayer source)
    {
        source.prepareCompleted -= OnVideoPrepared;
        source.Play();
        Debug.Log("✅ MR Video started (prepared)");
    }
    
    private void OnVideoError(VideoPlayer source, string message)
    {
        Debug.LogError($"❌ Video playback error: {message}");
    }
    
    // =====================================================
    // SCREEN CREATION
    // =====================================================
    private void CreateScreen()
    {
        screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
        screen.name = "MR_Video_Screen";
        screen.transform.SetParent(transform, false);
        
        // 🔥 CRITICAL FIX: Match XR camera layer (QuestCameraKit culling fix)
        screen.layer = xrCamera.gameObject.layer;
        
        // 🔥 INCREASED SCALE: 12m x 6.75m (16:9 aspect ratio)
        screen.transform.localScale = new Vector3(screenSize.x, screenSize.y, 1f);
        
        // Face the quad toward user
        screen.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        
        // Create material with fallback shader handling
        Shader unlitShader = Shader.Find("Unlit/Texture");
        if (unlitShader == null)
        {
            Debug.LogError("❌ Unlit/Texture shader not found! Add it to Project Settings > Graphics > Always Included Shaders");
            unlitShader = Shader.Find("Standard"); // Fallback
        }
        
        videoMaterial = new Material(unlitShader);
        videoMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
        
        MeshRenderer renderer = screen.GetComponent<MeshRenderer>();
        renderer.material = videoMaterial;
        
        // 🧪 CHECK 2: UNCOMMENT THIS TO VERIFY QUAD IS VISIBLE
        // renderer.material.color = Color.white;
        
        Debug.Log($"📍 Created video quad (12m x 6.75m) on layer: {LayerMask.LayerToName(screen.layer)}");
    }
    
    // =====================================================
    // VIDEO PLAYER (MATERIALOVERRIDE - MOST RELIABLE)
    // =====================================================
    private void SetupVideoPlayer(VideoClip clip)
    {
        videoPlayer = screen.AddComponent<VideoPlayer>();
        videoPlayer.source = VideoSource.VideoClip;
        videoPlayer.clip = clip;
        
        // MaterialOverride - bypasses RenderTexture issues
        videoPlayer.renderMode = VideoRenderMode.MaterialOverride;
        videoPlayer.targetMaterialRenderer = screen.GetComponent<MeshRenderer>();
        videoPlayer.targetMaterialProperty = "_MainTex";
        
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = true;
        videoPlayer.skipOnDrop = true;
        videoPlayer.aspectRatio = aspectRatio;
        
        // AUDIO
        AudioSource audioSource = screen.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0f;
        audioSource.playOnAwake = false;
        
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.EnableAudioTrack(0, true);
        videoPlayer.SetTargetAudioSource(0, audioSource);
    }
    
    // =====================================================
    // PLACEMENT (XR CAMERA REQUIRED)
    // =====================================================
    private void PlaceInFrontOfUser()
    {
        // Flatten forward vector to avoid vertical tilt
        Vector3 forwardFlat = Vector3.ProjectOnPlane(xrCamera.transform.forward, Vector3.up).normalized;
        transform.position = xrCamera.transform.position + forwardFlat * distanceFromUser;
        
        // Face the camera
        transform.LookAt(xrCamera.transform.position);
        transform.rotation = Quaternion.Euler(0f, transform.rotation.eulerAngles.y, 0f);
        
        Debug.Log($"📍 Video quad spawned at: {transform.position} | Layer: {LayerMask.LayerToName(screen.layer)}");
    }
    
    // =====================================================
    // CLEANUP
    // =====================================================
    private void Cleanup()
    {
        if (videoPlayer != null)
        {
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.errorReceived -= OnVideoError;
        }
        
        if (screen != null)
            Destroy(screen);
        
        if (videoMaterial != null)
            Destroy(videoMaterial);
    }
    
    private void OnDestroy()
    {
        Cleanup();
    }
}