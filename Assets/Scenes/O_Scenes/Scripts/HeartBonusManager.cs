using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;

[RequireComponent(typeof(ARTrackedImageManager))]
public class HeartBonusManager : MonoBehaviour
{
    private ARTrackedImageManager trackedImageManager;
    
    [Tooltip("Name of the image in Reference Library to detect (e.g., 'heart_symbol').")]
    public string heartImageName = "heart"; 

    [Tooltip("How many seconds to wait before the same image can heal you again.")]
    public float cooldownTime = 5.0f;

    private Dictionary<string, float> lastHealTime = new Dictionary<string, float>();

    void Awake()
    {
        trackedImageManager = GetComponent<ARTrackedImageManager>();
    }

    void OnEnable()
    {
        if(trackedImageManager)
            trackedImageManager.trackedImagesChanged += OnTrackedImagesChanged;
    }

    void OnDisable()
    {
        if(trackedImageManager)
            trackedImageManager.trackedImagesChanged -= OnTrackedImagesChanged;
    }

    void OnTrackedImagesChanged(ARTrackedImagesChangedEventArgs eventArgs)
    {
        // Check newly added or updated images
        foreach (var trackedImage in eventArgs.added)
            ProcessImage(trackedImage);

        foreach (var trackedImage in eventArgs.updated)
            ProcessImage(trackedImage);
    }

    void ProcessImage(ARTrackedImage img)
    {
        // Only process if tracking is good
        if (img.trackingState != TrackingState.Tracking) return;

        string name = img.referenceImage.name;
        
        Debug.Log($"[HeartBonus] DETECTED IMAGE: {name}"); // DEBUG LOG
Debug.Log(img);
Debug.Log(img.referenceImage);
        // ACCEPT ANY IMAGE in the library (simplest approach for now)
        // or check: if (name.Contains(heartImageName))
        {
            float now = Time.time;
Debug.Log(name);
Debug.Log(lastHealTime);

            if (!lastHealTime.ContainsKey(name)) lastHealTime[name] = -999f;

            // Check cooldown
            if (now - lastHealTime[name] >= cooldownTime)
            {
                // ADD LIFE!
                if (GameManager.Instance && GameManager.Instance.playerHealth)
                {
                    Debug.Log($"HEAL TRIGGERED by image: {name}");
                    GameManager.Instance.playerHealth.Heal(1);
                    
                    lastHealTime[name] = now;
                }
            }
        }
    }
}
