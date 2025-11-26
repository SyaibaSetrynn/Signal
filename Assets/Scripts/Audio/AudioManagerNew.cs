using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class SoundNew
{
    public string name;
    public AudioClip clip;
    [Tooltip("是否循环播放")]
    public bool loop = false;
}

public class AudioManagerNew : MonoBehaviour
{
    public static AudioManagerNew instance;
    
    
    public SoundNew[] musicSounds, sfxSounds;
    
    
    public AudioSource musicSource, sfxSource;

    public String currentMusic;
    private void Awake()
    {
        
        if (instance == null)
        {
            instance = this;
            //DontDestroyOnLoad(this.gameObject);
        }
        else
        {
            Destroy(this.gameObject);
        }
    }

    private void Start()
    {
        PlayMusic(currentMusic);
    }

    public void PlayMusic(string name)
    {
        SoundNew s = Array.Find(musicSounds, sound => sound.name == name);
        if (s == null)
        {
            Debug.LogWarning("Sound: " + name + " not found!");
            return;
        }
        musicSource.clip = s.clip;
        musicSource.loop = s.loop;
        musicSource.Play();
    }
    
    public void PlaySFX(string name)
    {
        SoundNew s = Array.Find(sfxSounds, sound => sound.name == name);
        if (s == null)
        {
            Debug.LogWarning("Sound: " + name + " not found!");
            return;
        }
        sfxSource.clip = s.clip;
        sfxSource.loop = s.loop;
        sfxSource.Play();
    }
    
    public void StopMusic()
    {
        musicSource.Stop();
    }
    
    public void StopSFX()
    {
        sfxSource.Stop();
    }
    
    public void StopMusicByTime(float time)
    {
        //turn down the volume of the music over time and stop it
        musicSource.volume = Mathf.Lerp(musicSource.volume, 0, time);
        if (musicSource.volume <= 0.1f)
        {
            musicSource.Stop();
        }
        
    }
    
    public void StartMusicByTime(float time)
    {
        //turn up the volume of the music over time
        musicSource.Play();
        
        musicSource.volume = Mathf.Lerp(musicSource.volume, 1, time);
    }
    
    
    public void ToggleMusic()
    {
        musicSource.mute = !musicSource.mute;
    }
    public void ToggleSFX()
    {
        sfxSource.mute = !sfxSource.mute;
    }
    public void MusicVolume(float volume)
    {
        musicSource.volume = volume;
    }
    public void SFXVolume(float volume)
    {
        sfxSource.volume = volume;
    }
    
    /// <summary>
    /// 设置音乐是否循环播放
    /// </summary>
    public void SetMusicLoop(bool loop)
    {
        musicSource.loop = loop;
    }
    
    /// <summary>
    /// 设置音效是否循环播放
    /// </summary>
    public void SetSFXLoop(bool loop)
    {
        sfxSource.loop = loop;
    }
    
    /// <summary>
    /// 播放音乐并设置是否循环
    /// </summary>
    public void PlayMusic(string name, bool loop)
    {
        SoundNew s = Array.Find(musicSounds, sound => sound.name == name);
        if (s == null)
        {
            Debug.LogWarning("Sound: " + name + " not found!");
            return;
        }
        musicSource.clip = s.clip;
        musicSource.loop = loop;
        musicSource.Play();
    }
    
    /// <summary>
    /// 播放音效并设置是否循环
    /// </summary>
    public void PlaySFX(string name, bool loop)
    {
        SoundNew s = Array.Find(sfxSounds, sound => sound.name == name);
        if (s == null)
        {
            Debug.LogWarning("Sound: " + name + " not found!");
            return;
        }
        sfxSource.clip = s.clip;
        sfxSource.loop = loop;
        sfxSource.Play();
    }
}
