using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("Refs")]
    public TextMeshProUGUI hpText;
    public TextMeshProUGUI scoreText;
    public GameObject gameOverPanel;
    public Button restartButton;
    public Button startButton;

    [Header("Hit Flash")]
    public Image hitFlashImage;          // ← HitFlash Image referenzieren
    public float flashMaxAlpha = 0.75f;  // Increased from 0.35 to 0.75 for visibility on mobile
    public float flashInTime  = 0.06f;
    public float flashOutTime = 0.25f;

    int lastHP = -1, lastScore = -1;
    Coroutine flashCo;
    Coroutine hpPunchCo;
    Coroutine scorePunchCo;

    void Awake()
    {
        if (Instance == null) Instance = this;
    }

    void Start()
    {
        ShowGameOver(false);
        if (startButton) startButton.gameObject.SetActive(true);
        if (startButton) startButton.onClick.AddListener(OnStartClicked);
        if (restartButton) restartButton.onClick.AddListener(OnRestartClicked);
        
        // Ensure flash is invisible start AND RED
        if (hitFlashImage) 
        {
            hitFlashImage.color = new Color(1f, 0f, 0f, 0f); // Red with 0 alpha
        }
    }

    void OnStartClicked()
    {
        if (startButton) startButton.gameObject.SetActive(false);
        GameManager.Instance.StartGame();
    }

    void OnRestartClicked()
    {
        ShowGameOver(false);
        GameManager.Instance.StartGame();
    }

    public void UpdateHP(int hp)
    {
        if (hp != lastHP && hpText)
        {
            // Color coding: 3=Green, 2=Yellow, 1=Red
            string colorHex = "#FFFFFF";
            if (hp >= 3) colorHex = "#4CAF50"; // Green
            else if (hp == 2) colorHex = "#FFEB3B"; // Yellow
            else if (hp <= 1) colorHex = "#F44336"; // Red

            hpText.text = $"HP: <color={colorHex}>{hp}</color>";
            lastHP = hp;

            if (hpPunchCo != null) StopCoroutine(hpPunchCo);
            hpPunchCo = StartCoroutine(PunchScale(hpText.transform));
        }
    }

    public void UpdateScore(int score)
    {
        if (score != lastScore && scoreText)
        {
            scoreText.text = $"SCORE: {score}";
            lastScore = score;

            if (scorePunchCo != null) StopCoroutine(scorePunchCo);
            scorePunchCo = StartCoroutine(PunchScale(scoreText.transform));
        }
    }

    IEnumerator PunchScale(Transform target)
    {
        float duration = 0.15f;
        Vector3 originalScale = Vector3.one;
        Vector3 targetScale = originalScale * 1.25f;

        // Scale up
        float el = 0f;
        while (el < duration)
        {
            el += Time.deltaTime;
            target.localScale = Vector3.Lerp(originalScale, targetScale, el / duration);
            yield return null;
        }

        // Scale down
        el = 0f;
        while (el < duration)
        {
            el += Time.deltaTime;
            target.localScale = Vector3.Lerp(targetScale, originalScale, el / duration);
            yield return null;
        }
        target.localScale = originalScale;
    }

    public void ShowGameOver(bool show)
    {
        if (gameOverPanel) gameOverPanel.SetActive(show);
        if (restartButton) restartButton.gameObject.SetActive(show);
    }

    // ---- Hit Flash API ----
    public void DoHitFlash()
    {
        if (!hitFlashImage) return;
        if (flashCo != null) StopCoroutine(flashCo);
        flashCo = StartCoroutine(HitFlashRoutine());
    }

    IEnumerator HitFlashRoutine()
    {
        if (hitFlashImage) hitFlashImage.gameObject.SetActive(true);

        // schnell aufblenden
        yield return FadeImage(hitFlashImage, 0f, flashMaxAlpha, flashInTime);
        // wieder ausblenden
        yield return FadeImage(hitFlashImage, flashMaxAlpha, 0f, flashOutTime);
        
        if (hitFlashImage) hitFlashImage.gameObject.SetActive(false);
    }

    IEnumerator FadeImage(Image img, float a0, float a1, float t)
    {
        float el = 0f;
        while (el < t)
        {
            el += Time.deltaTime;
            float k = Mathf.Clamp01(el / t);
            SetImageAlpha(img, Mathf.Lerp(a0, a1, k));
            yield return null;
        }
        SetImageAlpha(img, a1);
    }

    void SetImageAlpha(Image img, float a)
    {
        var c = img.color;
        c.a = a;
        img.color = c;
    }
}
