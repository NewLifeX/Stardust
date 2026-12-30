using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.Playwright;
using Stardust.E2ETests.Fixtures;
using Xunit;
using Xunit.Abstractions;

namespace Stardust.E2ETests.Tests;

/// <summary>StarWeb 全站页面冒烟：登录、逐页访问菜单页面并断言无服务端错误与 JS 崩溃</summary>
[Collection(StarWebCollection.Name)]
public class StarWebSmokeTests : IAsyncLifetime
{
    private static readonly String[] _errorMarkers =
    [
        "Server Error",
        "服务器错误",
        "An unhandled exception",
        "System.NullReferenceException",
        "System.InvalidOperationException",
        "XCode.Exceptions.XSqlException",
        "SQL logic error",
    ];

    /// <summary>已知的第三方/外部问题：只做告警，不计入回归失败</summary>
    private static readonly Dictionary<String, String> _knownIssues = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/Cube/Area"] = "百度地图 AK 未授权（getscript 返回 unauth=1），ECharts bmap 抛 getAxesOnZeroOf；属第三方地图密钥失效",
        ["/Admin/File"] = "文件管理默认关闭（CubeSetting.EnableFileManager=false），界面已隐藏入口，库中菜单行保留并返回 403；开启功能后即可访问",
    };

    private readonly StarWebAppFixture _fixture;
    private readonly ITestOutputHelper _output;
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private IBrowserContext? _context;
    private IPage? _page;

    public StarWebSmokeTests(StarWebAppFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        _context = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = _fixture.BaseUrl,
            IgnoreHTTPSErrors = true,
            ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
            // 站点按 Accept-Language 协商界面语言，固定浏览器区域语言以保证标题断言的确定性
            Locale = "zh-CN",
        });
        _page = await _context.NewPageAsync();

        var resp = await _page.GotoAsync("/Admin/User/Login", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30_000 });
        Assert.Equal(200, resp?.Status);

        await _page.FillAsync("#username", _fixture.UserName);
        await _page.FillAsync("#password", _fixture.Password);
        await _page.ClickAsync("#login-btn");
        await _page.WaitForURLAsync(url => !url.Contains("/Admin/User/Login", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions { Timeout = 30_000 });
    }

    public async Task DisposeAsync()
    {
        if (_context != null) await _context.DisposeAsync();
        if (_browser != null) await _browser.DisposeAsync();
        _playwright?.Dispose();
    }

    [Fact(DisplayName = "登录后进入看板或管理后台")]
    public async Task Login_EntersAdmin()
    {
        // 登录落地已改为看板根路径；保留 /Admin 兼容后台直达场景
        Assert.True(_page!.Url.EndsWith("/", StringComparison.Ordinal) || _page.Url.Contains("/Admin", StringComparison.OrdinalIgnoreCase),
            $"登录后应进入看板或管理后台，实际：{_page.Url}");

        // 站点标题来自程序集标题（当前为英文源文，浏览器标题未走界面语言翻译），故中英文名均视为正确
        var title = await _page.TitleAsync();
        Assert.True(title.Contains("星尘", StringComparison.Ordinal) || title.Contains("Stardust", StringComparison.OrdinalIgnoreCase),
            $"管理后台标题应包含站点名称，实际：{title}");
    }

    [Fact(DisplayName = "配置页与列表页随查询串语言切换，平台设置只提供客户端默认语言")]
    public async Task Language_SwitchesByQuery()
    {
        await _page!.GotoAsync("/Platform/StarServer?lang=en", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30_000 });
        var enConfig = await _page.Locator("body").InnerTextAsync();
        Assert.Contains("Service port", enConfig);
        Assert.DoesNotContain("服务端口", enConfig);
        Assert.Contains("Performance sampling target", enConfig);
        Assert.Contains("Enable the pipeline queue", enConfig);
        Assert.Contains("Show agent packages", enConfig);
        Assert.Equal("Temporary node access", (await _page.Locator("label[for='AllowAnonymousNodeAccess']").InnerTextAsync()).Trim());
        Assert.DoesNotContain("性能采样目标实例数", enConfig);
        // 界面语言统一由核心库基础配置提供；平台设置只暴露下发给客户端的默认语言
        Assert.DoesNotContain("界面配置", enConfig);

        await _page.GotoAsync("/Platform/StarServer?lang=zh-Hans", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30_000 });
        var zhConfig = await _page.Locator("body").InnerTextAsync();
        Assert.Contains("服务端口", zhConfig);
        Assert.DoesNotContain("Service port", zhConfig);
        Assert.Contains("性能采样目标实例数", zhConfig);
        Assert.Contains("启用安装引导页", zhConfig);
        Assert.Contains("显示代理安装包", zhConfig);
        Assert.Equal("节点临时放行", (await _page.Locator("label[for='AllowAnonymousNodeAccess']").InnerTextAsync()).Trim());
        Assert.DoesNotContain("Performance sampling target", zhConfig);

        await _page.GotoAsync("/Platform/StarServer?lang=zh-Hant", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30_000 });
        var zhtConfig = await _page.Locator("body").InnerTextAsync();
        Assert.Contains("效能取樣目標實例數", zhtConfig);
        Assert.DoesNotContain("Performance sampling target", zhtConfig);

        await _page.GotoAsync("/Nodes/Node?lang=en", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30_000 });
        var enNode = await _page.Locator("body").InnerTextAsync();
        Assert.Contains("Node management", enNode);
        Assert.DoesNotContain("节点管理", enNode);
    }

    [Fact(DisplayName = "节点列表：有 MAC 的节点显示唤醒入口")]
    public async Task NodeList_ShowsWakeAction()
    {
        if (_fixture.StardustDb is not { Length: > 0 } db || !File.Exists(db)) return;

        // 直接写入一台带 MAC 的节点，避免依赖站点初始数据；时间按 XCode 的 SQLite 文本格式写入
        var code = "E2E-WAKE-" + Guid.NewGuid().ToString("N")[..8];
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fffffff", CultureInfo.InvariantCulture);
        Int32 id;
        using (var conn = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = db }.ToString()))
        {
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "insert into Node (Name, Code, Enable, MACs, LastActive, CreateTime, UpdateTime) values ($name, $code, 1, 'AA-BB-CC-DD-EE-FF', $now, $now, $now); select last_insert_rowid();";
            cmd.Parameters.AddWithValue("$name", "E2E唤醒节点");
            cmd.Parameters.AddWithValue("$code", code);
            cmd.Parameters.AddWithValue("$now", now);
            id = Convert.ToInt32(cmd.ExecuteScalar());
        }

        try
        {
            var resp = await _page!.GotoAsync("/Nodes/Node", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30_000 });
            Assert.Equal(200, resp?.Status);

            var row = _page.Locator("table tbody tr", new() { HasTextString = "E2E唤醒节点" });
            Assert.Equal(1, await row.CountAsync());

            var link = row.Locator("a[data-action='action']", new() { HasTextString = "唤醒" });
            Assert.Equal(1, await link.CountAsync());
            Assert.Contains("WakeUp", await link.GetAttributeAsync("href") ?? "");
            Assert.Contains("同网段在线节点代发", await link.GetAttributeAsync("data-confirm") ?? "");

            // 批量工具栏同样提供唤醒入口
            var batch = _page.Locator("button[data-action='action']", new() { HasTextString = "唤醒" });
            Assert.True(await batch.CountAsync() > 0, "批量工具栏应显示唤醒按钮");

            // 走一次真实接口：测试库没有同网段在线节点，应返回明确提示而不是静默成功
            var api = await _page.Context.APIRequest.GetAsync($"/Nodes/Node/WakeUp?lang=zh-Hans&id={id}");
            Assert.Equal(200, api.Status);
            var body = await api.TextAsync();
            Assert.Contains("\"code\":400", body);
            Assert.True(body.Contains("无法唤醒") || body.Contains("unable to wake", StringComparison.OrdinalIgnoreCase), $"期望明确的无法唤醒提示，实际：{body}");

            var batchApi = await _page.Context.APIRequest.GetAsync($"/Nodes/Node/WakeUpBatch?lang=zh-Hans&keys={id}");
            Assert.Equal(200, batchApi.Status);
            var batchBody = await batchApi.TextAsync();
            Assert.Contains("\"code\":400", batchBody);
        }
        finally
        {
            using var conn = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = db }.ToString());
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "delete from Node where Code=$code";
            cmd.Parameters.AddWithValue("$code", code);
            cmd.ExecuteNonQuery();
        }
    }

    [Fact(DisplayName = "未登录访问业务页面被重定向到登录页")]
    public async Task Anonymous_RedirectedToLogin()
    {
        var context = await _browser!.NewContextAsync(new BrowserNewContextOptions { BaseURL = _fixture.BaseUrl });
        var page = await context.NewPageAsync();
        var resp = await page.GotoAsync("/Configs/AppConfig", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30_000 });

        var status = resp?.Status ?? 0;
        var redirected = page.Url.Contains("/Admin/User/Login", StringComparison.OrdinalIgnoreCase);
        var denied = status is 401 or 403;

        Assert.True(redirected || denied, $"未登录访问业务页面应跳转登录或被拒绝，实际 status={status} url={page.Url}");
        await context.DisposeAsync();
    }

    [Fact(DisplayName = "应用包旧路由已移除，返回 404")]
    public async Task LegacyPackageRoute_Returns404()
    {
        var resp = await _page!.GotoAsync("/Deployment/AppPackageVersion/Add?packageId=1", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30_000 });

        Assert.Equal(404, resp?.Status);
    }

    [Fact(DisplayName = "全部菜单页面：可访问、无服务端错误、无 JS 崩溃")]
    public async Task AllMenuPages_LoadNormally()
    {
        var menus = _fixture.GetMenuPages();
        _output.WriteLine($"菜单页面数量：{menus.Count}");
        Assert.NotEmpty(menus);

        var results = new List<PageCheckResult>();
        foreach (var menu in menus)
        {
            var result = await CheckPageAsync(menu);
            results.Add(result);
            var flag = result.Ok ? "OK" : result.Known ? "WARN" : "FAIL";
            _output.WriteLine($"[{flag}] {menu.Name} {menu.Url} -> {result.Status} {result.ElapsedMs}ms {(result.Known ? result.KnownNote : result.Detail)}");
        }

        WriteReport(results);

        var failures = results.Where(e => !e.Ok && !e.Known).ToList();
        Assert.True(failures.Count == 0, $"有 {failures.Count}/{results.Count} 个页面异常：{Environment.NewLine}" +
            String.Join(Environment.NewLine, failures.Select(e => $"  {e.Name} {e.Url} -> {e.Status} {e.Detail}")));
    }

    private async Task<PageCheckResult> CheckPageAsync(MenuPage menu)
    {
        var page = _page!;
        var consoleErrors = new List<String>();
        var pageErrors = new List<String>();

        void OnConsole(Object? sender, IConsoleMessage msg)
        {
            if (msg.Type == "error") consoleErrors.Add(msg.Text);
        }

        void OnPageError(Object? sender, String err) => pageErrors.Add(err);

        page.Console += OnConsole;
        page.PageError += OnPageError;

        var sw = Stopwatch.StartNew();
        var status = 0;
        var title = "";
        var detail = "";
        var body = "";
        try
        {
            var resp = await page.GotoAsync(menu.Url, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30_000 });
            status = resp?.Status ?? 0;

            try
            {
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 5_000 });
            }
            catch (TimeoutException)
            {
                // 长轮询页面不会进入 networkidle，忽略
            }

            title = await page.TitleAsync();
            body = await page.Locator("body").InnerTextAsync();
        }
        catch (Exception ex)
        {
            detail = ex.Message;
        }
        finally
        {
            page.Console -= OnConsole;
            page.PageError -= OnPageError;
            sw.Stop();
        }

        var reasons = new List<String>();
        if (status is 0 or >= 400) reasons.Add($"HTTP {status}");
        if (detail.Length > 0) reasons.Add(detail);
        if (page.Url.Contains("/Admin/User/Login", StringComparison.OrdinalIgnoreCase)) reasons.Add("会话失效被踢回登录页");
        if (pageErrors.Count > 0) reasons.Add($"JS 异常 {pageErrors.Count}：{String.Join(" | ", pageErrors.Take(2))}");
        if (body.Length < 20 && title.Length == 0) reasons.Add("页面空白");

        var marker = _errorMarkers.FirstOrDefault(e => body.Contains(e, StringComparison.OrdinalIgnoreCase));
        if (marker != null) reasons.Add($"响应含错误标记[{marker}]");

        // 列表列头不得残留未解析的单元格模板（如 {Name}）：模板应写在 ListField.Text，列名由字段描述提供
        var headers = await page.Locator("table thead th").AllInnerTextsAsync();
        var templated = headers.Select(e => e.Trim()).Where(e => e.StartsWith('{') && e.EndsWith('}')).ToList();
        if (templated.Count > 0) reasons.Add($"列头残留模板：{String.Join(" | ", templated.Take(3))}");

        var ok = reasons.Count == 0;
        var known = !ok && _knownIssues.TryGetValue(menu.Url, out var note);
        var knownNote = known ? _knownIssues[menu.Url] : "";
        if (!ok)
        {
            try
            {
                var dir = Path.Combine(_fixture.RepoRoot, "TestResults", "starweb-screenshots");
                Directory.CreateDirectory(dir);
                await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(dir, Sanitize(menu.Url) + ".png") });
            }
            catch
            {
                // 截图失败不影响断言
            }
        }

        return new PageCheckResult(menu.Name, menu.Url, status, sw.ElapsedMilliseconds, title, consoleErrors.Count, ok, known, knownNote,
            String.Join("；", reasons));
    }

    private void WriteReport(List<PageCheckResult> results)
    {
        var dir = Path.Combine(_fixture.RepoRoot, "TestResults");
        Directory.CreateDirectory(dir);

        var sb = new StringBuilder();
        sb.AppendLine("# StarWeb 全站页面巡检");
        sb.AppendLine();
        sb.AppendLine($"- 站点：{_fixture.BaseUrl}");
        sb.AppendLine($"- 时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"- 页面：{results.Count}，通过 {results.Count(e => e.Ok)}，已知问题 {results.Count(e => e.Known)}，失败 {results.Count(e => !e.Ok && !e.Known)}");
        sb.AppendLine();
        sb.AppendLine("| 页面 | 地址 | 状态 | 耗时(ms) | JS错误 | 标题 | 结果 |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var r in results)
        {
            var result = r.Ok ? "✅" : r.Known ? "⚠️ 已知问题：" + r.KnownNote : "❌ " + r.Detail;
            sb.AppendLine($"| {r.Name} | {r.Url} | {r.Status} | {r.ElapsedMs} | {r.ConsoleErrors} | {r.Title} | {result} |");
        }

        File.WriteAllText(Path.Combine(dir, "starweb-pages.md"), sb.ToString(), Encoding.UTF8);
    }

    private static String Sanitize(String url) => url.Trim('/').Replace('/', '_').Replace('?', '_').Replace('&', '_');

    private sealed record PageCheckResult(String Name, String Url, Int32 Status, Int64 ElapsedMs, String Title, Int32 ConsoleErrors, Boolean Ok, Boolean Known, String KnownNote, String Detail);
}
