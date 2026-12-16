using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>设置面板开关的状态文字：开启 / 关闭。</summary>
[RequireComponent(typeof(Toggle))]
public class FruitFly01ToggleLabel : MonoBehaviour
{
    public TMP_Text label;
    public string onText = "开启";
    public string offText = "关闭";

    Toggle t;

    void Awake()
    {
        t = GetComponent<Toggle>();
        Apply(t.isOn);
        t.onValueChanged.AddListener(Apply);
    }

    void Apply(bool on)
    {
        if (label) label.text = on ? onText : offText;
    }
}
