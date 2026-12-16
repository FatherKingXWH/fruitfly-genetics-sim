
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：SkipUnityLogo.cs
* 文件版本：1.0
* 创建时间：2024/08/27 03:04:31
* 作者名称：WXS
* 文件描述：

*****************************************************/

#if !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Scripting;

[Preserve]
public class SkipSplashScreen
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
    private static void BeforeSplashScreen()
    {
#if UNITY_WEBGL
        Application.focusChanged += RemoveSplashScreen;
#else
        System.Threading.Tasks.Task.Run(AsyncRemoveSplashScreen);
#endif
    }
 
#if UNITY_WEBGL
    private static void RemoveSplashScreen(bool obj)
    {
        Application.focusChanged -= RemoveSplashScreen;
        SplashScreen.Stop(SplashScreen.StopBehavior.StopImmediate);
    }
#else
    private static void AsyncRemoveSplashScreen()
    {
        SplashScreen.Stop(SplashScreen.StopBehavior.StopImmediate);
    }
#endif
}
#endif
