// 实验报告：WebGL 端打开报告链接 + 复制地址。
// 独立插件，不改动 ScriptLibrary/DataCommunication/Plugins/communication.jslib。
// C# 侧声明见 LabReport.cs（DllImport "__Internal"）。

// 用户点击手势栈内打开的空白窗口句柄。浏览器的弹窗拦截只允许手势栈内的
// window.open；上传回调是异步的，在那里再开窗口基本必被拦截，所以拆成两步：
// 提交时 PreparePopup 拿句柄，回调里 NavigatePopup 设置地址。
var ReportUrl_Popup = null;

var ReportUrl_CopyFallback = function (text) {
    try {
        var ta = document.createElement('textarea');
        ta.value = text;
        ta.setAttribute('readonly', '');
        ta.style.position = 'fixed';
        ta.style.top = '0';
        ta.style.left = '0';
        ta.style.opacity = '0';
        document.body.appendChild(ta);
        ta.focus();
        ta.select();
        ta.setSelectionRange(0, text.length);
        var ok = document.execCommand('copy');
        document.body.removeChild(ta);
        return !!ok;
    } catch (e) {
        return false;
    }
};

mergeInto(LibraryManager.library, {

    // 必须在用户点击手势栈内调用：先开一个空白窗口拿到句柄。
    // 返回 1 = 拿到句柄；0 = 被拦截或出错，C# 侧走「复制并关闭」分支。
    Report_PreparePopup: function () {
        try {
            ReportUrl_Popup = window.open('', '_blank');
            return ReportUrl_Popup ? 1 : 0;
        } catch (e) {
            ReportUrl_Popup = null;
            return 0;
        }
    },

    // 上传回调里调用：把手势栈内已打开的窗口导航到报告地址。
    // 窗口被用户关掉 / 导航被拦时返回 0，C# 侧走「复制并关闭」分支。
    Report_NavigatePopup: function (ptr) {
        var url = UTF8ToString(ptr);
        try {
            if (ReportUrl_Popup && !ReportUrl_Popup.closed) {
                ReportUrl_Popup.location.href = url;
                return 1;
            }
        } catch (e) { }
        ReportUrl_Popup = null;
        return 0;
    },

    // 复制报告地址到剪贴板。同步 execCommand（手势栈内可靠）+ clipboard API
    // 双通道，任一成功即返回 1，兼容 iframe / 非用户手势的回调场景。
    Report_CopyText: function (ptr) {
        var text = UTF8ToString(ptr);
        var ok = ReportUrl_CopyFallback(text);
        if (!ok && navigator.clipboard && navigator.clipboard.writeText) {
            try { navigator.clipboard.writeText(text); ok = true; } catch (e) { }
        }
        return ok ? 1 : 0;
    }

});
