using System;
using System.Globalization;
using NewLife;
using Stardust.Data;
using Xunit;

namespace Stardust.Tests;

/// <summary>历史备注展示翻译测试。设备下线备注按固定英文格式入库，展示时按当前界面语言翻译</summary>
[Collection("Localization")]
public class HistoryRemarkTests : IDisposable
{
    private readonly CultureInfo? _old = Localization.Culture;

    /// <summary>还原界面语言</summary>
    public void Dispose() => Localization.Culture = _old;

    [Fact(DisplayName = "设备下线备注按界面语言翻译，包含常见下线原因")]
    public void OfflineRemarkTranslated()
    {
        Localization.Culture = CultureInfo.GetCultureInfo("zh-Hans");

        const String remark = "StopLoop [ADMIN-PC/365C9DB1] login at 2026-12-29 07:20:29, last active at 2026-12-30 00:04:29";
        var rs = HistoryRemark.Localize(remark);

        Assert.Equal("服务停止 [ADMIN-PC/365C9DB1]登录于 2026-12-29 07:20:29，最后活跃于 2026-12-30 00:04:29", rs);
    }

    [Fact(DisplayName = "没有最后活跃时间的设备下线备注只翻译登录短语")]
    public void OfflineRemarkWithoutLastActive()
    {
        Localization.Culture = CultureInfo.GetCultureInfo("zh-Hans");

        Assert.Equal("离线 [node/abc]登录于 2026-12-29 07:20:29", HistoryRemark.Localize("Offline [node/abc] login at 2026-12-29 07:20:29"));
    }

    [Fact(DisplayName = "繁体界面使用繁体译文")]
    public void OfflineRemarkTranslatedToTraditionalChinese()
    {
        Localization.Culture = CultureInfo.GetCultureInfo("zh-Hant");

        const String remark = "StopLoop [ADMIN-PC/365C9DB1] login at 2026-12-29 07:20:29, last active at 2026-12-30 00:04:29";
        var rs = HistoryRemark.Localize(remark);

        Assert.Equal("服務停止 [ADMIN-PC/365C9DB1]登入於 2026-12-29 07:20:29，最後活躍於 2026-12-30 00:04:29", rs);
    }

    [Fact(DisplayName = "英文界面保持固定英文格式")]
    public void OfflineRemarkStaysEnglish()
    {
        Localization.Culture = CultureInfo.GetCultureInfo("en");

        const String remark = "StopLoop [ADMIN-PC/365C9DB1] login at 2026-12-29 07:20:29, last active at 2026-12-30 00:04:29";
        Assert.Equal(remark, HistoryRemark.Localize(remark));
    }

    [Fact(DisplayName = "未登记的下线原因保持原文")]
    public void UnknownReasonKeepsText()
    {
        Localization.Culture = CultureInfo.GetCultureInfo("zh-Hans");

        Assert.Equal("CustomReason [DEV]登录于 2026-12-29 07:20:29", HistoryRemark.Localize("CustomReason [DEV] login at 2026-12-29 07:20:29"));
    }

    [Fact(DisplayName = "非设备下线格式的历史备注原样返回")]
    public void OtherRemarkUnchanged()
    {
        Localization.Culture = CultureInfo.GetCultureInfo("zh-Hans");

        const String timeout = "[365C9DB1/365C9DB1]登录于 2026/12/29 上午7:20:29，最后活跃于 2026/12/30 上午12:04:48";
        Assert.Equal(timeout, HistoryRemark.Localize(timeout));

        const String json = "{\"Code\":\"365C9DB1\",\"Secret\":\"***\"}";
        Assert.Equal(json, HistoryRemark.Localize(json));

        const String partial = "StopLoop [ADMIN-PC/365C9DB1] 已经下线";
        Assert.Equal(partial, HistoryRemark.Localize(partial));
    }

    [Fact(DisplayName = "空备注原样返回")]
    public void NullOrEmptyUnchanged()
    {
        Assert.Null(HistoryRemark.Localize(null));
        Assert.Equal("", HistoryRemark.Localize(""));
    }
}
