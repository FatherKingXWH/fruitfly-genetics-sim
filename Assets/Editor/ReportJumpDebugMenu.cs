using UnityEditor;
using UnityEngine;

/// <summary>
/// 报告跳转成败【日志区分】的编辑器调试开关。
/// 开关本体在 LabReport.debugSimulateReportJumpFail（#if UNITY_EDITOR），
/// 只影响 TryOpenReportUrl 打出的日志（成功/失败），不改变 UI —— UI 始终弹【复制并关闭】。
/// 打包后该字段不存在，WebGL 走真实跳转结果打日志。
/// </summary>
public static class ReportJumpDebugMenu
{
    private const string PATH = "Tools/Debug/报告跳转/模拟跳转失败（仅日志）";

    [MenuItem(PATH)]
    static void Toggle()
    {
#if UNITY_EDITOR
        LabReport.debugSimulateReportJumpFail = !LabReport.debugSimulateReportJumpFail;
        Debug.Log("[ReportJumpDebug] 模拟跳转失败 = " + LabReport.debugSimulateReportJumpFail);
#endif
    }

    [MenuItem(PATH, true)]
    static bool Checked()
    {
#if UNITY_EDITOR
        Menu.SetChecked(PATH, LabReport.debugSimulateReportJumpFail);
#endif
        return true;
    }
}
