using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SoundEntry
{
    public string name;
    public AudioClip clip;
    public float volume = 1f;
    public float pitch = 1f;
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    /*public AudioSource[] sources;
    int index = 0;*/

    [Header("Sound Library")]
    public List<SoundEntry> sounds = new List<SoundEntry>();

    private Dictionary<string, SoundEntry> soundMap;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        soundMap = new Dictionary<string, SoundEntry>();
        foreach (var s in sounds)
            soundMap[s.name] = s;
    }

    // music
    public void PlayMusic(string name, bool loop = true)
    {
        if (!soundMap.TryGetValue(name, out var s)) return;

        musicSource.clip = s.clip;
        musicSource.volume = s.volume;
        musicSource.pitch = s.pitch;
        musicSource.loop = loop;
        musicSource.Play();
    }

    public void StopMusic()
    {
        musicSource.Stop();
    }

    // sfx
    public void PlaySFX(string name)//, bool full = false)
    {
        if (!soundMap.TryGetValue(name, out var s)) return;
        
        //if (!full)
        //{
            sfxSource.pitch = s.pitch;
            sfxSource.volume = s.volume;
            sfxSource.PlayOneShot(s.clip, s.volume);
        //}
        /*else
        {
            loopSource.pitch = s.pitch;
            loopSource.volume = s.volume;
            loopSource.clip = s.clip;
            loopSource.Play();
        }*/
    }

    public void StopPlay(string name)
    {

        if (name == "WalkEnd")
        {
            PlaySFX("WalkEnd");
        }
    }
}

