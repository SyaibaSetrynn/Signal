using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StartMusic : MonoBehaviour
{
    public string musicName;
    public bool noBGM;
    public bool continueToNextScene;
    public bool stopContinueMusic;
    private void Awake()
    {
        //Debug.Log("StartMusic Awake");

    }

    void Start()
    {
        ChangeMusic();

        if (continueToNextScene)
        {
            DontDestroyOnLoad( AudioManagerNew.instance.gameObject);
        }
        if (stopContinueMusic)
        {
            
        }

    }

    // Update is called once per frame
    void Update()
    {
        
    }
    
    public void ChangeMusic()
    {
        if (AudioManagerNew.instance.currentMusic != musicName)
        {   
            AudioManagerNew.instance.StopMusic();
            if (noBGM)
            {
                Debug.Log("NoBGM");
                AudioManagerNew.instance.currentMusic = null;
                
            }
            else
            {
                AudioManagerNew.instance.PlayMusic(musicName);
                Debug.Log("PlayMusic: " + musicName);
                AudioManagerNew.instance.currentMusic = musicName;
            }
            
            
            
        }
        else
        {
            Debug.Log("Already playing: " + musicName);
            //AudioManagerNew.instance.PlayMusic(musicName);
        }
    }
}
