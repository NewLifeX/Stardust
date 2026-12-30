#nullable enable
using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using NewLife;
using Stardust.Server;
using Xunit;

namespace ServerTest;

/// <summary>数据层多语言词表测试。验证 31 种语言全部注册并可翻译</summary>
[Collection("Localization")]
public class LocalizationTests : IDisposable
{
    private static readonly String[] _locales =
    [
        "ar", "bn", "cs", "da", "de", "el", "es", "fa", "fi", "fr", "he", "hi", "hu", "id", "it", "ja", "ko",
        "ms", "nb", "nl", "pl", "pt", "ro", "ru", "sv", "th", "tr", "uk", "vi", "zh-Hans", "zh-Hant",
    ];

    private readonly CultureInfo? _old = Localization.Culture;

    /// <summary>恢复原始目标语言</summary>
    public void Dispose() => Localization.Culture = _old;

    [Fact(DisplayName = "星尘数据层的31种语言词表全部注册")]
    public void DataLocalesRegistered()
    {
        RuntimeHelpers.RunModuleConstructor(typeof(Stardust.Data.Configs.ConfigData).Module.ModuleHandle);

        Assert.Equal(31, _locales.Length);

        foreach (var code in _locales)
        {
            Localization.Culture = new CultureInfo(code);

            Assert.NotEqual("Action cannot be empty.", Localization.Translate("Action cannot be empty."));
            Assert.NotEqual("Domain cannot be empty.", Localization.Translate("Domain cannot be empty."));
        }

        Localization.Culture = new CultureInfo("zh-Hans");
        Assert.Equal("版本号不能为空", Localization.Translate("Version cannot be empty."));
        Assert.Equal("不能为空！", Localization.Translate("Cannot be empty."));
    }

    [Fact(DisplayName = "服务端词表注册并支持中文翻译")]
    public void ServerLocalesRegistered()
    {
        RuntimeHelpers.RunModuleConstructor(typeof(global::Stardust.Server.Startup).Module.ModuleHandle);

        Localization.Culture = new CultureInfo("zh-Hans");
        Assert.Equal("必须指定节点", Localization.Translate("Node must be specified."));
        Assert.Equal("未登录！", Localization.Translate("Not logged in."));

        Localization.Culture = new CultureInfo("zh-Hant");
        Assert.Equal("必須指定節點", Localization.Translate("Node must be specified."));
    }

    [Fact(DisplayName = "平台设置全部字段描述在所有语言中均有译文")]
    public void StarServerSettingDescriptionsLocalized()
    {
        RuntimeHelpers.RunModuleConstructor(typeof(global::Stardust.Server.Startup).Module.ModuleHandle);

        var descriptions = typeof(StarServerSetting).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(e => e.GetDescription())
            .Where(e => !e.IsNullOrWhiteSpace())
            .ToArray();
        Assert.NotEmpty(descriptions);

        foreach (var code in _locales)
        {
            Localization.Culture = new CultureInfo(code);

            foreach (var description in descriptions)
                Assert.NotEqual(description, Localization.Translate(description));
        }
    }

    [Fact(DisplayName = "平台设置全部字段已分组且分组名与短标题可翻译")]
    public void StarServerSettingGroupedAndTitled()
    {
        RuntimeHelpers.RunModuleConstructor(typeof(global::Stardust.Server.Startup).Module.ModuleHandle);

        var properties = typeof(StarServerSetting).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Assert.NotEmpty(properties);

        var titles = new System.Collections.Generic.HashSet<String>();
        foreach (var property in properties)
        {
            var category = property.GetCustomAttribute<CategoryAttribute>()?.Category;
            Assert.False(category.IsNullOrWhiteSpace(), $"{property.Name} 缺少 Category");
            titles.Add(category!);

            var displayName = property.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName;
            if (!displayName.IsNullOrEmpty()) titles.Add(displayName!);
        }

        foreach (var code in _locales.Append("en"))
        {
            // 中文源文在繁体与日文中允许同形，其余语言必须提供译文
            if (code is "zh-Hans" or "zh-Hant" or "ja") continue;

            Localization.Culture = new CultureInfo(code);

            foreach (var title in titles)
                Assert.NotEqual(title, Localization.Translate(title));
        }
    }

    [Fact(DisplayName = "平台设置长标题已缩短并按用途归组")]
    public void StarServerSettingTitlesShortened()
    {
        var nodeAccess = typeof(StarServerSetting).GetProperty(nameof(StarServerSetting.AllowAnonymousNodeAccess))!;
        Assert.Equal("节点临时放行", nodeAccess.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName);
        Assert.Equal("节点接入", nodeAccess.GetCustomAttribute<CategoryAttribute>()?.Category);
    }

    [Fact(DisplayName = "平台设置枚举选项可翻译为其他语言")]
    public void StarServerSettingEnumLabelsLocalized()
    {
        RuntimeHelpers.RunModuleConstructor(typeof(global::Stardust.Server.Startup).Module.ModuleHandle);

        var labels = new[]
        {
            ClearModes.Truncate.GetDescription()!,
            ClearModes.Delete.GetDescription()!,
            HomeSummaryModes.Hidden.GetDescription()!,
            HomeSummaryModes.Magnitude.GetDescription()!,
            HomeSummaryModes.Exact.GetDescription()!,
        };

        foreach (var code in _locales)
        {
            // 简体中文为源文语言，繁体与日文允许中文源文同形，均不强制译文与源文不同
            if (code is "zh-Hans" or "zh-Hant" or "ja") continue;

            Localization.Culture = new CultureInfo(code);

            foreach (var label in labels)
                Assert.NotEqual(label, Localization.Translate(label));
        }
    }

    [Fact(DisplayName = "平台默认语言优先于核心配置并归一化")]
    public void PlatformDefaultLanguageOverridesCore()
    {
        var set = new StarServerSetting();
        Assert.Equal("zh-CN", set.GetDefaultLanguage("zh-CN"));
        Assert.Equal("auto", set.GetDefaultLanguage(null));

        set.DefaultLanguage = "zh-TW";
        Assert.Equal("zh-Hant", set.GetDefaultLanguage("en"));

        set.DefaultLanguage = "en-US";
        Assert.Equal("en", set.GetDefaultLanguage("zh-Hans"));

        // 无法识别时回退核心配置，避免向客户端下发无效语言
        set.DefaultLanguage = "xx-XX";
        Assert.Equal("ja", set.GetDefaultLanguage("ja"));

        set.DefaultLanguage = " ";
        Assert.Equal("ja", set.GetDefaultLanguage("ja"));
    }

    [Fact(DisplayName = "启用多语言时应用核心默认语言并保留日志语言")]
    public void UseLocalizationAppliesDefaultLanguage()
    {
        var core = NewLife.Setting.Current;
        var oldLanguage = core.Language;
        var oldDefault = core.DefaultLanguage;
        var oldForced = Localization.ForcedLanguage;
        var oldLog = Localization.LogCulture;
        var oldDefaultCulture = Localization.DefaultCulture;
        try
        {
            core.Language = "";
            core.DefaultLanguage = "zh-CN";

            var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
            global::Stardust.Server.StardustLocalizationExtensions.UseStardustLocalization(app);

            // DefaultLanguage 作为请求兜底，也是登录/心跳下发给客户端的平台默认语言
            Assert.Equal("zh-CN", Localization.DefaultCulture?.Name);
            // 日志语言跟随默认语言，不再被宿主语言覆盖
            Assert.Equal("zh-CN", Localization.LogCulture?.Name);
            // 界面语言仍按请求识别，不锁定
            Assert.Null(Localization.Culture);
        }
        finally
        {
            core.Language = oldLanguage;
            core.DefaultLanguage = oldDefault;
            Localization.SetLanguage(oldForced);
            Localization.LogCulture = oldLog;
            Localization.SetDefaultLanguage(oldDefaultCulture?.Name);
        }
    }
}

/// <summary>多语言测试集合。Localization.Culture 是进程级全局状态，禁止与其它测试并行</summary>
[CollectionDefinition("Localization", DisableParallelization = true)]
public class LocalizationCollection { }
