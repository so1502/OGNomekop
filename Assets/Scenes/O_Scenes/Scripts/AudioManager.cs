using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Music Clips")]
    public AudioClip backgroundMusic;
    public float backgroundMusicPitch = 1.2f;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Auto-assign or Create sources if missing
        if (musicSource == null) 
        {
            musicSource = GetComponent<AudioSource>();
            if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
        }

        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        }

        if (backgroundMusic != null)
        {
            Debug.Log("AudioManager: Playing background music: " + backgroundMusic.name);
            PlayMusic(backgroundMusic);
        }
        else
        {
            Debug.LogWarning("AudioManager: No background music clip assigned!");
        }
    }

    public void PlayMusic(AudioClip clip)
    {
        if (musicSource == null) return;
        musicSource.clip = clip;
        musicSource.pitch = backgroundMusicPitch;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource != null) musicSource.Stop();
    }

    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null) sfxSource.PlayOneShot(clip);
    }
}
