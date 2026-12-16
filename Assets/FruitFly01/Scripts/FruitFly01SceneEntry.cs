using SK.Framework;
using UnityEngine;

/// <summary>
/// 01 独立场景入口（挂在 FruitFly01_01 场景根物体上）。
/// Main.Init() 带 [RuntimeInitializeOnLoadMethod]，会无条件实例化 SKFramework 并加载旧商业模拟的 MainView。
/// 本组件在 Start 阶段接管：卸载框架默认视图，进入 01 主菜单。
/// 用独立场景而不是改 Main.Init，避免影响依赖旧入口的 40+ 视图。
/// </summary>
public sealed class FruitFly01SceneEntry : MonoBehaviour
{
    [SerializeField] private bool enterMainMenuOnStart = true;

    private void Start()
    {
        if (enterMainMenuOnStart) EnterMainMenu();
    }

    public void EnterMainMenu()
    {
        if (Main.UI == null)
        {
            Debug.LogError("[FruitFly01] Main.UI 未初始化，无法进入 01 主菜单");
            return;
        }

        // 卸载框架自动加载的旧商业模拟视图（不存在时安全返回）
        Main.UI.UnloadView<TopButtonView>();
        Main.UI.UnloadView<MainView>();

        // 进入 01 主菜单
        Main.UI.ShowOrLoadView<FruitFly01MainMenuView>();
        Debug.Log("[FruitFly01] 01 场景入口：已进入主菜单");
    }
}
