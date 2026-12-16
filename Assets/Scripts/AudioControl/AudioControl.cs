using SK.Framework;
using System;
using System.Collections;
using UnityEngine;

public class AudioControl : MonoBehaviour
{
    private AudioSource audio;
    private Action audioAction;
    private Coroutine coro;
    public float audioLength;

    void Awake()
    {
        audio = GetComponent<AudioSource>();
    }

    public void PlayAudio(string path, Action audioAction = null)
    {
        AudioClip clip = Resources.Load<AudioClip>($"Audio/{path}");
        Main.RobotStartTalk();

        if (clip)
        {
            audioLength = clip.length;
            audio.clip = clip;
            audio.Play();

            if (coro != null)
            {
                StopCoroutine(coro);
            }

            coro = StartCoroutine(CheckAudio());
        }
        else
        {
            Debug.LogError($"音频不存在:{path}");
            audioAction?.Invoke();
        }

        this.audioAction = audioAction;
    }

    IEnumerator CheckAudio()
    {
        Debug.Log($"CheckAudio {audioLength}");

        int time = 0;
        while (time < audioLength)
        {
            yield return Main.DataManager.waitSecond;
            time++;
        }

        if (audioAction != null)
        {
            audioAction();
        }
        else
        {
            Main.RobotStopTalk();
        }
    }

    public void StopAudio()
    {
        audio.Pause();
        if (coro != null)
        {
            StopCoroutine(coro);
        }
        if (audioAction != null)
        {
            audioAction();
        }
        else
        {
            Main.RobotStopTalk();
        }
    }
}
