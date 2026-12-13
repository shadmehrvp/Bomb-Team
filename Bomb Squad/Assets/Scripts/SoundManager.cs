using System;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager instance {get ; private set;}
    [SerializeField] private AudioSource sfxSounds;
    public AudioClip tick;
    public AudioClip win;
    public AudioClip explosion;
    public AudioClip pass;
    public AudioClip lose;



    private void Awake()
    {
        if (SoundManager.instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void Play(AudioClip audioClip)
    {
        if (sfxSounds == null || audioClip == null) return;
        sfxSounds.PlayOneShot(audioClip);
    }
}
