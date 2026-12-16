using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogView : UIView
{
    public TextMeshProUGUI content;
    public Button button;
    private Action nextAction;
    private Action audioEndAction;
    public Image character;
    public Text nameText;
    private AudioSource audio;
    private Coroutine audioCoro;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        button.onClick.AddListener(ButtonEvent);
        audio = GetComponent<AudioSource>();
    }

    public void SetDialog(DialogData data)
    {
        character.sprite = Main.DataManager.specialAtlas.GetSprite(data.Speakimage);
        content.text = data.Content;
        //content.LateFramePunctuationFormat();
        nameText.text = data.Speakname;
        audio.clip = Resources.Load<AudioClip>($"Audio/{data.Audio}");
        audio.Play();

        if (audio.clip)
        {
            if (audioCoro != null)
            {
                StopCoroutine(audioCoro);
            }
            audioCoro = StartCoroutine(CheckAudioEnd(audio.clip.length));
        }
    }

    IEnumerator CheckAudioEnd(float Length)
    {
        float timer = 0;
        while (timer < Length)
        {
            yield return Main.DataManager.waitFrame;
            timer += Time.deltaTime;
        }
        audioEndAction?.Invoke();
        //audioEndAction = null;
    }

    public void SetAudioEndAction(Action action = null)
    {
        audioEndAction = action;
    }

    public void SetContent(string str)
    {
        content.text = str;
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

    private void ButtonEvent()
    {
        nextAction?.Invoke();
    }
}
