using UnityEditor;
using UnityEngine;

/// <summary>
/// Module2 准入闸门的编辑器调试开关。
/// 开关本体在 MoudleBase.debugBypassMoudle1Gate（#if UNITY_EDITOR），
/// 这里只提供一个可点击的菜单入口，方便跳步测试时直接进 Module2。
/// 打包后该字段不存在，闸门必然生效。
/// </summary>
public static class MoudleGateDebugMenu
{
    private const string PATH = "Tools/Debug/Module2 准入闸门/跳过 Module1 完成检查";

    [MenuItem(PATH)]
    static void Toggle()
    {
#if UNITY_EDITOR
        MoudleBase.debugBypassMoudle1Gate = !MoudleBase.debugBypassMoudle1Gate;
        Debug.Log("[MoudleGateDebug] 跳过 Module1 完成检查 = " + MoudleBase.debugBypassMoudle1Gate);
#endif
    }

    [MenuItem(PATH, true)]
    static bool Checked()
    {
#if UNITY_EDITOR
        Menu.SetChecked(PATH, MoudleBase.debugBypassMoudle1Gate);
#endif
        return true;
    }
}
