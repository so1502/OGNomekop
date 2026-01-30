using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject menuPanel;

    public static bool IsPaused { get; private set; }

    private bool isOpen = false;

    void Awake()
    {
        // Sicherheit: Spiel läuft normal beim Szenenstart
        Time.timeScale = 1f;
        IsPaused = false;

        if (menuPanel != null)
            menuPanel.SetActive(false);
    }

    // Pause-Button
    public void ToggleMenu()
    {
        isOpen = !isOpen;

        if (menuPanel != null)
            menuPanel.SetActive(isOpen);

        IsPaused = isOpen;
        Time.timeScale = isOpen ? 0f : 1f;
    }

    // Resume-Button
    public void CloseMenu()
    {
        isOpen = false;
        IsPaused = false;

        if (menuPanel != null)
            menuPanel.SetActive(false);

        Time.timeScale = 1f;
    }

    // Restart Level
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        isOpen = false;

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

 public void BackToStartScreen()
{
    Time.timeScale = 1f;
    IsPaused = false;
    isOpen = false;

    // Debug Updater killen
    var debugUpdater = GameObject.Find("Debug Updater");
    if (debugUpdater != null && debugUpdater.scene.name == "DontDestroyOnLoad")
    {
        Destroy(debugUpdater);
    }

    SceneManager.LoadScene(0);
}


    // Close Game
    public void QuitGame()
    {
        Time.timeScale = 1f;
        IsPaused = false;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
