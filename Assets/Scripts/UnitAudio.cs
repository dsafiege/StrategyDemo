using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UnitAudio : MonoBehaviour
{
    public AudioSource sourceLong;
    public AudioSource sourceShort;
    public AudioClip walkClip;
    public AudioClip[] damageClips;
    public float volume;

    public void PlayWalk()
    {
        sourceLong.clip = walkClip;
        sourceLong.volume = volume;
        if (!sourceLong.isPlaying)
            sourceLong.Play();
    }

    public void PlayAttack()
    {
        sourceShort.clip = damageClips[Random.Range(1,damageClips.Length) - 1];
        sourceShort.volume = volume;
        if (!sourceShort.isPlaying)
            sourceShort.Play();
    }

    public void StopLongSource()
    {
        sourceLong.Stop();
    }

    public void StopShortSource()
    {
        sourceShort.Stop();
    }
}

