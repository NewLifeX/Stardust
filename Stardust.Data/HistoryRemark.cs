using System;
using System.Text.RegularExpressions;
using NewLife;

namespace Stardust.Data;

/// <summary>历史备注展示。数据库保存英文规范格式，展示时按当前界面语言翻译</summary>
/// <remarks>
/// 设备下线备注由 NewLife.Remoting 的 DeviceActions.FormatOfflineRemark 按固定英文格式写入，保证审计数据与写入进程语言无关。
/// 管理端列表、详情与看板展示前经 <see cref="Localize"/> 翻译其中的固定短语与常见下线原因，其余备注原样返回。
/// </remarks>
public static class HistoryRemark
{
    #region 属性
    /// <summary>设备下线备注。固定格式：原因 [设备/会话] login at yyyy-MM-dd HH:mm:ss[, last active at yyyy-MM-dd HH:mm:ss]</summary>
    private static readonly Regex _offline = new(@"^(?<reason>.+?) \[(?<target>[^\[\]]+)\] login at (?<login>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})(?:, last active at (?<active>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}))?$", RegexOptions.Compiled);

    /// <summary>常见下线原因。由客户端上报，未列出的原因保持原文</summary>
    private static readonly String[] _reasons =
    [
        "Offline", "StopLoop", "ProcessExit", "Shutdown", "SetServer", "stop",
        "agent stopping", "once mode completed", "server migration",
    ];
    #endregion

    #region 方法
    /// <summary>按当前界面语言翻译历史备注</summary>
    /// <param name="remark">历史备注。仅识别框架固定格式的设备下线备注，其余内容原样返回</param>
    /// <returns>当前界面语言的备注</returns>
    public static String Localize(String remark)
    {
        if (remark.IsNullOrEmpty()) return remark;

        var match = _offline.Match(remark);
        if (!match.Success) return remark;

        var reason = match.Groups["reason"].Value;
        if (Array.IndexOf(_reasons, reason) >= 0) reason = L.T(reason);

        var target = match.Groups["target"].Value;
        var login = match.Groups["login"].Value;
        if (match.Groups["active"].Success)
        {
            var active = match.Groups["active"].Value;
            return L.T("{0} [{1}] login at {2}, last active at {3}", reason, target, login, active);
        }

        return L.T("{0} [{1}] login at {2}", reason, target, login);
    }
    #endregion
}
