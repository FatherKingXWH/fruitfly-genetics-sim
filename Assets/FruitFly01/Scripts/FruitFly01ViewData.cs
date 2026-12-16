using SK.Framework.UI;

/// <summary>视图数据：遵循 SKFramework 的 IViewData 约定，避免视图之间直接互写字段。</summary>
public class FruitFly01SettingsData : IViewData
{
    public float music = 0.5f;
    public float sfx = 0.5f;
    public float voice = 0.5f;
    public bool musicOn = true;
    public bool sfxOn = true;
    public bool voiceOn = true;
}

public class FruitFly01LoadingData : IViewData
{
    public float progress;
}

public class FruitFly01LoadFailedData : IViewData
{
    public string reason;
}
