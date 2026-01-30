using UnityEngine;
using UnityEngine.UI;

#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

public class CameraBackground : MonoBehaviour
{
    public RawImage rawImage;          // Assign in Inspector
    public AspectRatioFitter fitter;   // Optional: assign in Inspector

    private WebCamTexture _webCamTexture;

    void Start()
    {
        // 1) ANDROID: make sure we have camera permission
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            Permission.RequestUserPermission(Permission.Camera);
            Debug.Log("Requested camera permission. Restart this scene after permission is granted.");
            return;
        }
#endif

        // 2) Check for cameras
        if (WebCamTexture.devices.Length == 0)
        {
            Debug.LogWarning("No camera detected on this device.");
            return;
        }

        // 3) Pick device depending on platform
        WebCamDevice selectedDevice = WebCamTexture.devices[0];

#if UNITY_ANDROID && !UNITY_EDITOR
        // On Android build: try to pick the BACK camera (not isFrontFacing)
        foreach (var dev in WebCamTexture.devices)
        {
            if (!dev.isFrontFacing)   // back camera
            {
                selectedDevice = dev;
                break;
            }
        }
#else
        // In Editor / PC / Mac: just use the first available camera
        selectedDevice = WebCamTexture.devices[0];
#endif

        Debug.Log("Using camera: " + selectedDevice.name);

        // 4) Create and start WebCamTexture
        _webCamTexture = new WebCamTexture(
            selectedDevice.name,
            Screen.width,
            Screen.height,
            30
        );

        rawImage.texture = _webCamTexture;
        rawImage.material.mainTexture = _webCamTexture;

        _webCamTexture.Play();
    }

    void Update()
    {
        if (_webCamTexture == null || !_webCamTexture.isPlaying)
            return;

        // Keep aspect ratio (optional but recommended)
        if (fitter != null && _webCamTexture.width > 100)
        {
            float videoRatio = (float)_webCamTexture.width / _webCamTexture.height;
            fitter.aspectRatio = videoRatio;
        }

        // Fix rotation
        int orient = -_webCamTexture.videoRotationAngle;
        rawImage.rectTransform.localEulerAngles = new Vector3(0, 0, orient);

        // Fix mirroring (some cameras are vertically mirrored)
        Vector3 scale = rawImage.rectTransform.localScale;
        scale.x = _webCamTexture.videoVerticallyMirrored ? -1 : 1;
        rawImage.rectTransform.localScale = scale;
    }

    void OnDisable()
    {
        if (_webCamTexture != null)
        {
            _webCamTexture.Stop();
        }
    }
}
