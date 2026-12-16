using SK.Framework.UI;
using System;
using TMPro;
using UnityEngine.UI;

/// <summary>01-02 游戏设置。Resources/UI/FruitFly01SettingsView.prefab。</summary>
public class FruitFly01SettingsView : FruitFly01ViewBase
{
    public Button btnBack;
    public Button btnNewSave;
    public Toggle toggleMusic;
    public Toggle toggleSfx;
    public Toggle toggleVoice;
    public Slider sliderMusic;
    public Slider sliderSfx;
    public Slider sliderVoice;
    public TMP_Text pctMusic;
    public TMP_Text pctSfx;
    public TMP_Text pctVoice;

    /// <summary>业务入口：开始新存档（留接口，由存档模块接入）。</summary>
    public Action NewSaveAction;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        BindVolume(sliderMusic, pctMusic, toggleMusic);
        BindVolume(sliderSfx, pctSfx, toggleSfx);
        BindVolume(sliderVoice, pctVoice, toggleVoice);

        // 设置是盖在主菜单上的模态弹层：关闭只需隐藏自己（主菜单一直在下层）
        if (btnBack != null) btnBack.onClick.AddListener(() => Hide());
        if (btnNewSave != null) btnNewSave.onClick.AddListener(() =>
        {
            NewSaveAction?.Invoke();
            Hide();
        });
        Apply(data as FruitFly01SettingsData);
    }

    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);
        // 模态：打开时关掉背景 View 的射线，避免鼠标移到底层按钮上仍触发 hover/点击
        SuppressBackgroundRaycasts();
        Apply(data as FruitFly01SettingsData);
    }

    protected override void OnHide()
    {
        // 弹层关闭时还原背景射线，否则主菜单按钮会永久失效
        RestoreBackgroundRaycasts();
        base.OnHide();
    }

    public void Apply(FruitFly01SettingsData d)
    {
        if (d == null) return;
        SetChannel(sliderMusic, toggleMusic, d.music, d.musicOn);
        SetChannel(sliderSfx, toggleSfx, d.sfx, d.sfxOn);
        SetChannel(sliderVoice, toggleVoice, d.voice, d.voiceOn);
    }

    public FruitFly01SettingsData Collect()
    {
        return new FruitFly01SettingsData
        {
            music = sliderMusic != null ? sliderMusic.value : 0f,
            sfx = sliderSfx != null ? sliderSfx.value : 0f,
            voice = sliderVoice != null ? sliderVoice.value : 0f,
            musicOn = toggleMusic != null && toggleMusic.isOn,
            sfxOn = toggleSfx != null && toggleSfx.isOn,
            voiceOn = toggleVoice != null && toggleVoice.isOn
        };
    }

    static void SetChannel(Slider s, Toggle t, float v, bool on)
    {
        if (t != null) t.isOn = on;
        if (s != null) s.value = v;
    }
}
