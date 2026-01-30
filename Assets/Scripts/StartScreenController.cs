using UnityEngine;
using UnityEngine.SceneManagement;

// Add missing references for UI
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class StartScreenController : MonoBehaviour
{
    [Header("UI Animation Refs")]
    public RectTransform logoRect;
    public GameObject buttonsContainer; // Assign the parent of buttons (or the buttons themselves)
    public List<Button> levelButtons;   // Drag ButtonLevel1, 2, 3 here

    private Vector3 logoOriginalPos;
    private Vector3 logoOriginalScale;

    void Awake()
    {
        if (logoRect) 
        {
            logoOriginalPos = logoRect.anchoredPosition;
            logoOriginalScale = logoRect.localScale;
        }
    }

    void Start()
    {
        StartCoroutine(IntroSequence());
    }

    IEnumerator IntroSequence()
    {
        // 1. Hide buttons
        if (buttonsContainer) buttonsContainer.SetActive(false);
        foreach(var b in levelButtons) if(b) b.transform.localScale = Vector3.zero;

        // 2. Prepare Logo (Big & Center)
        if (logoRect)
        {
            // Assuming anchor is center (0,0) or we just offset it
            logoRect.anchoredPosition = Vector2.zero; 
            logoRect.localScale = logoOriginalScale * 3.0f; 
        }

        yield return new WaitForSeconds(0.5f);

        // 3. Move Logo Up & Show Buttons
        if (buttonsContainer) buttonsContainer.SetActive(true); // Enable container so buttons can be seen (but zero scale)

        float duration = 1.0f;
        float t = 0f;
        Vector3 startScale = (logoRect != null) ? logoRect.localScale : Vector3.one;

        // Cascade buttons slightly delayed
        StartCoroutine(AnimateButtons());

        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0, 1, t / duration);

            if (logoRect)
            {
                logoRect.anchoredPosition = Vector2.Lerp(Vector2.zero, logoOriginalPos, k);
                logoRect.localScale = Vector3.Lerp(startScale, logoOriginalScale, k);
            }
            yield return null;
        }

        if (logoRect)
        {
            logoRect.anchoredPosition = logoOriginalPos;
            logoRect.localScale = logoOriginalScale;
        }
    }

    IEnumerator AnimateButtons()
    {
        yield return new WaitForSeconds(0.4f); // Wait for logo to start moving

        foreach (var b in levelButtons)
        {
            if (b == null) continue;
            b.gameObject.SetActive(true);
            
            // Scale Up Pop
            float dur = 0.4f;
            float time = 0f;
            while(time < dur)
            {
                time += Time.deltaTime;
                float k = Mathf.Sin((time/dur) * Mathf.PI * 0.5f);
                b.transform.localScale = Vector3.one * k;
                yield return null;
            }
            b.transform.localScale = Vector3.one;
            yield return new WaitForSeconds(0.15f);
        }
    }

    public void OnPlayButtonPressed()
    {
        PlayerPrefs.SetInt("EnemyCount", 1);  // default 1 enemy
        PlayerPrefs.Save();
        SceneManager.LoadScene("MainScene");
    }

    // Called by Level 1, 2, 3 buttons (in the level select UI)
    public void LevelButtonPressed(int level)
    {
        PlayerPrefs.SetInt("EnemyCount", Mathf.Clamp(level, 1, 3));
        PlayerPrefs.Save();

        // Load gameplay scene
        SceneManager.LoadScene("MainScene");
    }
    
}
