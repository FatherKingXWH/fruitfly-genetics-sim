using SK.Framework;
using SK.Framework.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using WisdomTree.Xuxiaohao.Function;

public class TopButtonView : UIView
{
    public GameObject topObj;
    public Button helpButton;
    public Toggle fullScreenButton;
    public Button ExitButton;
    public Toggle audioButton;
    private UnityAction exitAction;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        helpButton.onClick.AddListener(ShowHelp);
        fullScreenButton.onValueChanged.AddListener(ScreenToggle);
        audioButton.onValueChanged.AddListener(PlayBgm);
        ExitButton.onClick.AddListener(Exit);
#if !UNITY_EDITOR
        fullScreenButton.isOn = WebGLFullScreen.isFullScreen();
#endif
    }

    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);
#if !UNITY_EDITOR
        fullScreenButton.isOn = WebGLFullScreen.isFullScreen();
#endif
    }

    public void ShowHelp()
    {
        Main.UI.ShowOrLoadView<HelpView>(ViewLevel.POP);
    }

    void ScreenToggle(bool doFull)
    {
        if (doFull != WebGLFullScreen.isFullScreen())
        {
            WebGLFullScreen.Toggle();
        }

#if !UNITY_EDITOR
        Debug.LogError($"fullScreen {WebGLFullScreen.isFullScreen()}");
#endif
    }

    void PlayBgm(bool doPlay)
    {
        Main.Audio.BGM.Play(!doPlay);
    }

    void Exit()
    {
        exitAction?.Invoke();
    }

    public void SetButtonShow(bool show)
    {
        topObj.SetActive(show);
        helpButton.gameObject.SetActive(show);
        ExitButton.gameObject.SetActive(show);
        audioButton.gameObject.SetActive(show);
    }

    public void SetExitAction(UnityAction action)
    {
        exitAction = action;
    }
}