/**
 * 浏览器 SDK 测试：在 Node 中伪造浏览器全局对象，验证登录、心跳、上报、
 * Beacon、自动埋点、路由变化与 JS 错误采集。
 */

'use strict';

const assert = require('assert');

const SERVER = 'http://stardust.test';
const INITIAL_TRACE_ID = '4bf92f3577b34da6a3ce929d0e0e4736';
const INITIAL_PARENT_ID = '00f067aa0ba902b7';
const INITIAL_TRACEPARENT = `00-${INITIAL_TRACE_ID}-${INITIAL_PARENT_ID}-01`;

// ========== 浏览器全局伪造 ==========

class MemoryStorage {
    constructor() {
        this.map = new Map();
    }
    getItem(key) {
        const value = this.map.get(String(key));
        return value === undefined ? null : value;
    }
    setItem(key, value) {
        this.map.set(String(key), String(value));
    }
    removeItem(key) {
        this.map.delete(String(key));
    }
    clear() {
        this.map.clear();
    }
}

function createEventTarget(extra) {
    const listeners = Object.create(null);
    const target = Object.assign({
        addEventListener(type, fn) {
            if (!listeners[type]) listeners[type] = [];
            listeners[type].push(fn);
        },
        removeEventListener(type, fn) {
            const list = listeners[type];
            if (!list) return;
            const index = list.indexOf(fn);
            if (index >= 0) list.splice(index, 1);
        },
        _emit(type, event) {
            const evt = event || {};
            evt.type = type;
            if (!evt.target) evt.target = target;
            const list = (listeners[type] || []).slice();
            for (let i = 0; i < list.length; i++) list[i].call(target, evt);
            return evt;
        },
        _listeners: listeners,
    }, extra || {});
    return target;
}

const location = {
    href: 'https://example.com/app/',
    origin: 'https://example.com',
    pathname: '/app/',
    search: '',
    hash: '',
};

function updateLocation(url) {
    if (!url) return;
    const parsed = new URL(String(url), location.href);
    location.href = parsed.href;
    location.pathname = parsed.pathname;
    location.search = parsed.search;
    location.hash = parsed.hash;
}

const history = {
    pushState(state, title, url) {
        updateLocation(url);
    },
    replaceState(state, title, url) {
        updateLocation(url);
    },
};

const documentObject = createEventTarget({
    hidden: false,
    visibilityState: 'visible',
    readyState: 'complete',
});

const beaconCalls = [];
const navigatorObject = {
    userAgent: 'Mozilla/5.0 TestBrowser',
    platform: 'Win32',
    userAgentData: { platform: 'Windows 11' },
    hardwareConcurrency: 8,
    sendBeacon(url, data) {
        beaconCalls.push({ url: url, data: data });
        return true;
    },
};

const navigationEntry = {
    navigationStart: 100,
    domainLookupStart: 110,
    domainLookupEnd: 130,
    connectStart: 140,
    connectEnd: 200,
    requestStart: 210,
    responseStart: 260,
    domContentLoadedEventStart: 300,
    domContentLoadedEventEnd: 400,
    loadEventStart: 450,
    loadEventEnd: 500,
};

const performanceObject = {
    timeOrigin: 1700000000000,
    memory: {
        usedJSHeapSize: 12345678,
        totalJSHeapSize: 23456789,
    },
    getEntriesByType(type) {
        if (type === 'navigation') return [navigationEntry];
        if (type === 'paint') return [{ name: 'first-contentful-paint', startTime: 250 }];
        return [];
    },
    now() {
        return 0;
    },
};

const performanceObservers = [];
class FakePerformanceObserver {
    constructor(callback) {
        this.callback = callback;
        this.types = [];
        this.disconnected = false;
        performanceObservers.push(this);
    }
    observe(options) {
        if (options && options.type) this.types.push(options.type);
    }
    disconnect() {
        this.disconnected = true;
    }
    emit(type, entries) {
        if (this.disconnected || this.types.indexOf(type) === -1) return;
        this.callback({ getEntries: () => entries });
    }
}

const fetchCalls = [];
let loginCalls = 0;
const reportResponse = {
    Period: 15,
    MaxSamples: 2,
    MaxErrors: 3,
    Timeout: 4000,
    MaxTagLength: 600,
    RequestTagLength: 256,
    EnableMeter: true,
    Excludes: ['ignore-me'],
};

function jsonResponse(data, status) {
    return {
        status: status || 200,
        ok: (status || 200) < 400,
        json() {
            return Promise.resolve(data);
        },
    };
}

function fakeFetch(url, init) {
    const text = String(url);
    fetchCalls.push({ url: text, init: init || {} });

    if (text.indexOf(SERVER + '/App/Login') === 0) {
        loginCalls++;
        return Promise.resolve(jsonResponse({
            code: 0,
            data: { Token: 'browser-token', Expire: 7200 },
        }));
    }
    if (text.indexOf('/App/Login') !== -1) {
        return Promise.resolve(jsonResponse({ code: 0, data: { Token: 'ignored-login' } }));
    }
    if (text.indexOf('/App/Ping') !== -1) {
        return Promise.resolve(jsonResponse({
            code: 0,
            data: { Token: 'browser-renewed', Expire: 7200 },
        }));
    }
    if (text.indexOf('/Trace/Report') !== -1) {
        return Promise.resolve(jsonResponse({ code: 0, data: reportResponse }));
    }
    if (text.indexOf('fail') !== -1) {
        return Promise.resolve(jsonResponse({ code: 500, message: 'mock failure' }, 500));
    }
    return Promise.resolve(jsonResponse({ code: 0, data: { ok: true } }));
}

class FakeXMLHttpRequest {
    constructor() {
        this._listeners = Object.create(null);
        this.headers = Object.create(null);
        this.status = 0;
    }
    open(method, url) {
        this.method = method;
        this.url = url;
    }
    setRequestHeader(name, value) {
        this.headers[String(name).toLowerCase()] = value;
    }
    addEventListener(type, fn) {
        if (!this._listeners[type]) this._listeners[type] = [];
        this._listeners[type].push(fn);
    }
    send() {
        this.status = 200;
        this._emit('load');
    }
    _emit(type) {
        const list = (this._listeners[type] || []).slice();
        for (let i = 0; i < list.length; i++) list[i].call(this, { type: type });
    }
}
FakeXMLHttpRequest.prototype.__fake = true;

const fakeWindow = createEventTarget({
    document: documentObject,
    location: location,
    history: history,
    navigator: navigatorObject,
    performance: performanceObject,
    localStorage: new MemoryStorage(),
    sessionStorage: new MemoryStorage(),
    fetch: fakeFetch,
    XMLHttpRequest: FakeXMLHttpRequest,
    PerformanceObserver: FakePerformanceObserver,
});

function setGlobal(name, value) {
    try {
        global[name] = value;
    } catch (err) {
        // 某些只读全局变量无法覆盖
    }
}

setGlobal('window', fakeWindow);
setGlobal('document', documentObject);
setGlobal('location', location);
setGlobal('navigator', navigatorObject);
setGlobal('performance', performanceObject);
setGlobal('localStorage', fakeWindow.localStorage);
setGlobal('sessionStorage', fakeWindow.sessionStorage);
setGlobal('fetch', fakeFetch);
setGlobal('XMLHttpRequest', FakeXMLHttpRequest);
setGlobal('PerformanceObserver', FakePerformanceObserver);

// 必须在前面的全局伪造完成后再加载 SDK
const BrowserTracer = require('../src/browser');
const middlewareBrowser = require('../src/middleware/browser');

let passed = 0;
let failed = 0;

async function test(name, fn) {
    try {
        await fn();
        console.log(`✅ ${name}`);
        passed++;
    } catch (err) {
        console.error(`❌ ${name}`);
        console.error(`   ${err && err.stack ? err.stack : err}`);
        failed++;
    }
}

function waitFor(predicate, timeout) {
    const start = Date.now();
    return new Promise((resolve, reject) => {
        const tick = function () {
            let ok = false;
            try {
                ok = predicate();
            } catch (err) {
                reject(err);
                return;
            }
            if (ok) {
                resolve();
                return;
            }
            if (Date.now() - start > (timeout || 2000)) {
                reject(new Error('等待条件超时'));
                return;
            }
            setTimeout(tick, 10);
        };
        tick();
    });
}

function parseBody(call) {
    try {
        return JSON.parse(call.init.body);
    } catch (err) {
        return null;
    }
}

function getHeaderValue(headers, name) {
    if (!headers) return null;
    if (typeof headers.get === 'function') return headers.get(name);
    const lower = name.toLowerCase();
    for (const key of Object.keys(headers)) {
        if (key.toLowerCase() === lower) return headers[key];
    }
    return null;
}

function findCalls(pathPart) {
    return fetchCalls.filter(function (call) {
        return call.url.indexOf(pathPart) !== -1;
    });
}

function findBuilder(body, name) {
    if (!body || !Array.isArray(body.Builders)) return null;
    for (let i = 0; i < body.Builders.length; i++) {
        if (body.Builders[i].Name === name) return body.Builders[i];
    }
    return null;
}

async function main() {
    const tracer = new BrowserTracer({
        server: SERVER,
        appId: 'BrowserApp',
        appName: 'Browser App',
        secret: 'browser-secret',
        version: '2.3.4',
        period: 120,
        heartbeatPeriod: 30,
        debug: false,
        initialTraceparent: INITIAL_TRACEPARENT,
    });

    try {
        await test('全局导出与 clientId 持久化', async () => {
            assert.strictEqual(fakeWindow.StardustBrowserTracer, BrowserTracer, '应暴露 StardustBrowserTracer');
            assert.strictEqual(fakeWindow.Stardust.version, require('../package.json').version, '应暴露 version');
            assert.strictEqual(typeof fakeWindow.Stardust.createTracer, 'function', '应暴露 createTracer');
            assert.strictEqual(typeof middlewareBrowser.installBrowserInterceptors, 'function', '中间件应重新导出');

            const first = tracer.clientId;
            assert.ok(/^browser@[0-9a-f]{32}$/.test(first), 'clientId 格式应为 browser@32位十六进制');
            assert.strictEqual(fakeWindow.localStorage.getItem('stardust.clientId.BrowserApp'), first, 'clientId 应持久化');

            const second = new BrowserTracer({ server: SERVER, appId: 'BrowserApp' });
            assert.strictEqual(second.clientId, first, '相同 appId 应复用 clientId');

            const created = fakeWindow.Stardust.createTracer({ server: SERVER, appId: 'BrowserApp' });
            assert.ok(created instanceof BrowserTracer, 'createTracer 应返回浏览器追踪器');
        });

        await test('登录请求携带 Version / IP / ClientId 并缓存令牌', async () => {
            const before = loginCalls;
            await tracer.start();

            assert.strictEqual(loginCalls, before + 1, '应发起一次登录');
            const logins = findCalls(SERVER + '/App/Login');
            const call = logins[logins.length - 1];
            const body = parseBody(call);
            assert.ok(body, '登录请求应有 JSON 正文');
            assert.strictEqual(body.AppId, 'BrowserApp', 'AppId 应匹配');
            assert.strictEqual(body.AppName, 'Browser App', 'AppName 应匹配');
            assert.strictEqual(body.Secret, 'browser-secret', 'Secret 应匹配');
            assert.strictEqual(body.Version, '2.3.4', '登录应携带 Version');
            assert.strictEqual(body.IP, '', '浏览器 IP 应为空');
            assert.strictEqual(body.ClientId, tracer.clientId, 'ClientId 应匹配');

            const cached = JSON.parse(fakeWindow.sessionStorage.getItem('stardust.token.BrowserApp'));
            assert.strictEqual(cached.token, 'browser-token', '登录令牌应缓存');
            assert.ok(cached.expire > Date.now(), '缓存应包含未来过期时间');
        });

        await test('心跳 Info 包含内存与硬件信息', async () => {
            await tracer._ping();

            const pings = findCalls('/App/Ping');
            assert.ok(pings.length > 0, '应发送心跳');
            const call = pings[pings.length - 1];
            const body = parseBody(call);

            assert.strictEqual(call.init.headers.Authorization, 'Bearer browser-token', '心跳应携带令牌');
            assert.strictEqual(body.Id, 0, 'Id 应为 0');
            assert.strictEqual(body.Name, 'Browser App', 'Name 应匹配');
            assert.strictEqual(body.Version, '2.3.4', 'Version 应匹配');
            assert.strictEqual(body.CommandLine, 'Mozilla/5.0 TestBrowser', 'CommandLine 应为 UA');
            assert.strictEqual(body.UserName, '', 'UserName 应为空');
            assert.strictEqual(body.MachineName, 'Windows 11', 'MachineName 应取 userAgentData.platform');
            assert.strictEqual(body.IP, '', 'IP 应为空');
            assert.strictEqual(body.StartTime, new Date(1700000000000).toISOString(), 'StartTime 应取 timeOrigin');
            assert.strictEqual(body.ProcessorTime, 0, 'ProcessorTime 应为 0');
            assert.strictEqual(body.CpuUsage, 0, 'CpuUsage 应为 0');
            assert.strictEqual(body.WorkingSet, 12345678, 'WorkingSet 应取 usedJSHeapSize');
            assert.strictEqual(body.HeapSize, 23456789, 'HeapSize 应取 totalJSHeapSize');
            assert.strictEqual(body.Threads, 8, 'Threads 应取 hardwareConcurrency');
            assert.strictEqual(body.Handles, 0, 'Handles 应为 0');
            assert.strictEqual(body.Connections, 0, 'Connections 应为 0');
            assert.strictEqual(body.GCCount, 0, 'GCCount 应为 0');
            assert.strictEqual(body.Listens, 'https://example.com', 'Listens 应为页面 origin');
            assert.ok(Math.abs(body.Time - Date.now()) < 10000, 'Time 应接近当前时间');
        });

        await test('上报包含 Version / Info / Builders 并应用响应参数', async () => {
            fetchCalls.length = 0;

            const span = tracer.newSpan('manual.op');
            span.setTag('manual-tag');
            span.finish();
            await tracer.flush();

            const reports = findCalls('/Trace/Report');
            assert.strictEqual(reports.length, 1, '应上报一次');
            const body = parseBody(reports[0]);

            assert.strictEqual(body.AppId, 'BrowserApp', 'AppId 应匹配');
            assert.strictEqual(body.AppName, 'Browser App', 'AppName 应匹配');
            assert.strictEqual(body.ClientId, tracer.clientId, 'ClientId 应匹配');
            assert.strictEqual(body.Version, '2.3.4', '上报应携带 Version');
            assert.ok(body.Info, '上报应包含 Info');
            assert.strictEqual(body.Info.Version, '2.3.4', 'Info.Version 应匹配');
            assert.ok(Array.isArray(body.Builders) && body.Builders.length > 0, '应包含 Builders');

            const manual = findBuilder(body, 'manual.op');
            assert.ok(manual, '应包含手动埋点');
            assert.strictEqual(manual.Total, 1, '手动埋点计数应匹配');
            assert.strictEqual(manual.Samples[0].Tag, 'manual-tag', '样本 Tag 应匹配');
            assert.strictEqual(manual.Samples[0].TraceId, INITIAL_TRACE_ID, '页面内手动埋点应复用页面 TraceId');

            const pageLoad = findBuilder(body, 'page:load');
            assert.ok(pageLoad, '应包含页面加载埋点');
            assert.strictEqual(pageLoad.Samples[0].Tag, 'dns=20;tcp=60;ttfb=50;dom=100;load=50', '页面加载 Tag 应匹配');
            assert.strictEqual(pageLoad.Samples[0].TraceId, INITIAL_TRACE_ID, 'page:load 应复用后端 TraceId');
            assert.strictEqual(pageLoad.Samples[0].ParentId, INITIAL_PARENT_ID, 'page:load 应挂到后端 SpanId 下');

            assert.strictEqual(tracer.period, 15, 'Period 应被应用');
            assert.strictEqual(tracer.maxSamples, 2, 'MaxSamples 应被应用');
            assert.strictEqual(tracer.maxErrors, 3, 'MaxErrors 应被应用');
            assert.strictEqual(tracer.maxTagLength, 600, 'MaxTagLength 应被应用');
            assert.strictEqual(tracer.requestTagLength, 256, 'RequestTagLength 应被应用');
            assert.ok(tracer.excludes.indexOf('ignore-me') >= 0, 'Excludes 应被应用');
            assert.ok(tracer._reportTimer, '上报定时器应存在');
        });

        await test('pagehide 使用 fetch keepalive 上报，令牌只放 Authorization 头', async () => {
            const span = tracer.newSpan('beacon.span');
            span.finish();
            assert.strictEqual(tracer._builders.size, 1, '应有一个待上报构建器');

            beaconCalls.length = 0;
            fetchCalls.length = 0;
            fakeWindow._emit('pagehide');

            const reports = findCalls('/Trace/Report');
            assert.strictEqual(beaconCalls.length, 0, '不应调用 sendBeacon');
            assert.strictEqual(reports.length, 1, '应使用 fetch 上报一次');
            const call = reports[0];
            assert.strictEqual(call.url, SERVER + '/Trace/Report', '上报 URL 不应携带令牌');
            assert.strictEqual(call.init.method, 'POST', '离页上报应使用 POST');
            assert.strictEqual(call.init.keepalive, true, '离页上报应使用 keepalive');
            assert.strictEqual(call.init.credentials, 'same-origin', '离页上报应沿用默认凭据模式');
            assert.strictEqual(getHeaderValue(call.init.headers, 'Content-Type'), 'application/json', '应发送 JSON 正文');
            assert.ok(tracer._token, '离页时应有可用令牌');
            assert.strictEqual(getHeaderValue(call.init.headers, 'Authorization'), 'Bearer ' + tracer._token, '令牌应放在 Authorization 头');

            const payload = parseBody(call);
            assert.strictEqual(payload.Version, '2.3.4', '离页上报应携带 Version');
            assert.ok(findBuilder(payload, 'beacon.span'), '离页上报应包含待上报构建器');
            assert.strictEqual(tracer._builders.size, 0, '离页上报后构建器应清空');
        });

        await test('页面隐藏暂停心跳，恢复可见立即心跳', async () => {
            const before = findCalls('/App/Ping').length;

            documentObject.hidden = true;
            documentObject.visibilityState = 'hidden';
            documentObject._emit('visibilitychange');
            await new Promise((resolve) => setTimeout(resolve, 50));
            assert.strictEqual(findCalls('/App/Ping').length, before, '隐藏时不应心跳');

            documentObject.hidden = false;
            documentObject.visibilityState = 'visible';
            documentObject._emit('visibilitychange');
            await waitFor(function () {
                return findCalls('/App/Ping').length > before;
            });
        });

        await test('fetch 使用全 URL 作为埋点名，方法与 URL 写入标签', async () => {
            assert.strictEqual(tracer._builders.has('https://example.com/api/data'), false, '初始不应存在');

            await fakeWindow.fetch('/api/data?q=1');
            const sameOrigin = tracer._builders.get('https://example.com/api/data');
            assert.ok(sameOrigin, '同源请求应生成全 URL 埋点');
            assert.strictEqual(tracer._builders.has('GET /api/data'), false, '名称不应再带 GET 前缀');
            assert.strictEqual(sameOrigin.total, 1, '同源请求计数应匹配');
            assert.strictEqual(sameOrigin.samples[0].tag, 'method=GET;url=https://example.com/api/data?q=1', 'Tag 应包含方法与完整 URL');

            const dataCalls = findCalls('/api/data?q=1');
            const dataHeaders = dataCalls[dataCalls.length - 1].init.headers || {};
            const traceparent = getHeaderValue(dataHeaders, 'traceparent');
            assert.ok(/^00-[0-9a-f]{32}-[0-9a-f]{16}-01$/.test(traceparent || ''), 'fetch 应注入 traceparent');
            assert.strictEqual(traceparent.split('-')[1], INITIAL_TRACE_ID, 'fetch 应复用页面 TraceId');
            assert.strictEqual(sameOrigin.samples[0].traceId, INITIAL_TRACE_ID, 'fetch 埋点应复用页面 TraceId');

            await fakeWindow.fetch('/api/data?q=2', { method: 'POST' });
            assert.strictEqual(sameOrigin.total, 2, '同 URL 的 GET/POST 应聚合到同一埋点');
            assert.strictEqual(sameOrigin.samples[1].tag, 'method=POST;url=https://example.com/api/data?q=2', 'POST 方法应写入标签');

            await fakeWindow.fetch('https://api.example.com/users?x=1');
            const crossOrigin = tracer._builders.get('https://api.example.com/users');
            assert.ok(crossOrigin, '跨域请求应生成完整 URL 埋点');
            assert.strictEqual(crossOrigin.samples[0].tag, 'method=GET;url=https://api.example.com/users?x=1');
            const crossCalls = findCalls('https://api.example.com/users?x=1');
            assert.strictEqual(
                getHeaderValue(crossCalls[crossCalls.length - 1].init.headers, 'traceparent'),
                null,
                '跨域请求默认不注入 traceparent，避免触发 CORS 预检'
            );

            await fakeWindow.fetch('https://api.example.com:8443/orders?x=1');
            const withPort = tracer._builders.get('https://api.example.com:8443/orders');
            assert.ok(withPort, '带非默认端口的跨域请求应保留端口于完整 URL 名称中');
            assert.strictEqual(withPort.samples[0].tag, 'method=GET;url=https://api.example.com:8443/orders?x=1');

            await fakeWindow.fetch('/api/fail');
            const failed = tracer._builders.get('https://example.com/api/fail');
            assert.ok(failed, '失败请求应生成埋点');
            assert.strictEqual(failed.errors, 1, '状态码 >=400 应计为错误');

            for (const name of tracer._builders.keys()) {
                assert.ok(!/^(GET|POST|PUT|DELETE|PATCH|HEAD|OPTIONS) /.test(name), '自动埋点名称不应以请求方法开头: ' + name);
            }

            const countBefore = tracer._builders.size;
            await fakeWindow.fetch('/Trace/Report?Token=x');
            await fakeWindow.fetch('/App/Login');
            await fakeWindow.fetch('/App/Ping');
            await fakeWindow.fetch('/stardust/browser-config?appId=BrowserApp');
            await fakeWindow.fetch('/stardust/browser-token', { method: 'POST' });
            assert.strictEqual(tracer._builders.size, countBefore, '监控接口与 SDK 自身端点不应生成埋点');

            const savedExcludes = tracer.excludes;
            try {
                tracer.excludes = ['GET /legacy/*'];
                await fakeWindow.fetch('/legacy/ping');
                assert.strictEqual(tracer._builders.has('https://example.com/legacy/ping'), false, '旧版 GET 路径排除规则应继续生效');
            } finally {
                tracer.excludes = savedExcludes;
            }
        });

        await test('XMLHttpRequest 使用全 URL 名称并把方法放入标签', async () => {
            const xhr = new FakeXMLHttpRequest();
            xhr.open('POST', '/api/xhr?q=1');
            xhr.send();

            const builder = tracer._builders.get('https://example.com/api/xhr');
            assert.ok(builder, 'XHR 应生成埋点');
            assert.strictEqual(tracer._builders.has('POST /api/xhr'), false, 'XHR 名称不应再带 POST 前缀');
            assert.strictEqual(builder.total, 1, 'XHR 计数应匹配');
            assert.strictEqual(builder.samples[0].tag, 'method=POST;url=https://example.com/api/xhr?q=1', 'XHR 标签应包含方法与完整 URL');
            assert.ok(/^00-[0-9a-f]{32}-[0-9a-f]{16}-01$/.test(xhr.headers.traceparent || ''), 'XHR 应注入 traceparent');
            assert.strictEqual(xhr.headers.traceparent.split('-')[1], INITIAL_TRACE_ID, 'XHR 应复用页面 TraceId');
        });

        await test('withSpan 维护活动 Span 栈并继承上下文', async () => {
            let parent = null;
            let child = null;

            tracer.withSpan('ctx.parent', function (span) {
                parent = span;
                child = tracer.newSpan('ctx.child');
                child.finish();
            });

            assert.ok(parent, '应返回父 Span');
            assert.strictEqual(parent._finished, true, 'withSpan 结束时应结算父 Span');
            assert.strictEqual(child.parentId, parent.id, '子 Span 父 ID 应匹配');
            assert.strictEqual(child.traceId, parent.traceId, '子 Span 应继承 TraceId');
            assert.strictEqual(tracer._spanStack.length, 0, '活动 Span 栈应清空');
        });

        await test('页面内 Span 共用页面 TraceId', async () => {
            const first = tracer.newSpan('page.first');
            const second = tracer.newSpan('page.second');
            first.finish();
            second.finish();

            assert.strictEqual(first.traceId, INITIAL_TRACE_ID, '页面内 Span 应复用后端 TraceId');
            assert.strictEqual(second.traceId, INITIAL_TRACE_ID, '多个页面内 Span 应共享同一 TraceId');
        });

        await test('SPA 路由变化生成 page:view 埋点且去重', async () => {
            fakeWindow.history.pushState({}, '', '/app/users?id=1');
            const users = tracer._builders.get('page:view /app/users');
            assert.ok(users, 'pushState 应生成 page:view');
            assert.strictEqual(users.total, 1, '首次路由计数应为 1');

            fakeWindow.history.pushState({}, '', '/app/users?id=2');
            assert.strictEqual(tracer._builders.get('page:view /app/users').total, 1, '连续相同路径应去重');

            fakeWindow.history.pushState({}, '', '/app/orders');
            assert.ok(tracer._builders.get('page:view /app/orders'), '新路径应生成埋点');

            location.href = 'https://example.com/app/home';
            location.pathname = '/app/home';
            fakeWindow._emit('popstate');
            assert.ok(tracer._builders.get('page:view /app/home'), 'popstate 应生成埋点');
        });

        await test('JS 错误、Promise 拒绝与资源错误生成埋点', async () => {
            fakeWindow._emit('error', {
                message: 'boom',
                filename: 'app.js',
                lineno: 12,
                colno: 3,
                error: new Error('boom'),
            });

            const jsError = tracer._builders.get('error:js');
            assert.ok(jsError, '应生成 error:js');
            assert.strictEqual(jsError.total, 1, 'error:js 计数应匹配');
            assert.ok(jsError.errorSamples[0].error.indexOf('Error: boom') >= 0, '错误消息应被记录');
            assert.ok(jsError.errorSamples[0].tag.indexOf('source=app.js') >= 0, 'Tag 应包含来源');

            fakeWindow._emit('unhandledrejection', { reason: new Error('rejected') });
            assert.strictEqual(tracer._builders.get('error:js').total, 2, 'Promise 拒绝应计入 error:js');

            fakeWindow._emit('error', {
                target: { tagName: 'IMG', src: 'https://example.com/missing.png' },
            });
            const resourceError = tracer._builders.get('error:resource');
            assert.ok(resourceError, '应生成 error:resource');
            assert.ok(resourceError.errorSamples[0].error.indexOf('IMG') >= 0, '资源错误应记录元素类型');
        });

        await test('相同 appId 复用 sessionStorage 中的令牌', async () => {
            const before = loginCalls;
            const previousFetch = fakeWindow.fetch;
            fakeWindow.fetch = fakeFetch;

            const cachedTracer = new BrowserTracer({
                server: SERVER,
                appId: 'BrowserApp',
                appName: 'Browser App',
                version: '2.3.4',
                period: 120,
            });
            try {
                await cachedTracer.start();
                assert.strictEqual(loginCalls, before, '有缓存令牌时不应重新登录');
            } finally {
                await cachedTracer.stop();
                fakeWindow.fetch = previousFetch;
            }
        });

        await test('tokenProvider 替代登录并缓存令牌', async () => {
            const before = loginCalls;
            let providerCalls = 0;
            const previousFetch = fakeWindow.fetch;
            fakeWindow.fetch = fakeFetch;

            const providerTracer = new BrowserTracer({
                server: SERVER,
                appId: 'ProviderApp',
                appName: 'Provider App',
                version: '2.3.4',
                tokenProvider: async function () {
                    providerCalls++;
                    return { token: 'provider-token', expire: 3600 };
                },
                period: 120,
            });
            try {
                await providerTracer.start();
                assert.strictEqual(providerCalls, 1, 'tokenProvider 应被调用一次');
                assert.strictEqual(loginCalls, before, '不应调用登录接口');

                const span = providerTracer.newSpan('provider.op');
                span.finish();
                fetchCalls.length = 0;
                await providerTracer.flush();

                const reports = findCalls('/Trace/Report');
                assert.ok(reports.length > 0, '应上报');
                assert.strictEqual(reports[reports.length - 1].init.headers.Authorization, 'Bearer provider-token', '应使用 provider 令牌');
                const body = parseBody(reports[reports.length - 1]);
                assert.strictEqual(body.AppId, 'ProviderApp', 'AppId 应匹配');

                const cached = JSON.parse(fakeWindow.sessionStorage.getItem('stardust.token.ProviderApp'));
                assert.strictEqual(cached.token, 'provider-token', 'provider 令牌应缓存');
            } finally {
                await providerTracer.stop();
                fakeWindow.fetch = previousFetch;
            }
        });

        await test('中转模式不登录、按配置地址上报且不带令牌', async () => {
            const before = loginCalls;
            const relayTracer = new BrowserTracer({
                mode: 'relay',
                appId: 'RelayApp',
                appName: 'Relay App',
                reportUrl: SERVER + '/stardust/collect',
                period: 120,
            });

            try {
                await relayTracer.start();
                assert.strictEqual(loginCalls, before, '中转模式不应登录星尘');
                assert.strictEqual(relayTracer._pingTimer, null, '中转模式不应发送心跳');

                const span = relayTracer.newSpan('relay.op');
                span.finish();
                fetchCalls.length = 0;
                await relayTracer.flush();

                const reports = findCalls('/stardust/collect');
                assert.strictEqual(reports.length, 1, '应上报到中转地址');
                assert.ok(reports[0].url.indexOf('Token=') === -1, '中转模式不应携带星尘令牌');
                assert.strictEqual(getHeaderValue(reports[0].init.headers, 'Authorization'), null, '中转模式不应带 Authorization 头');
                const body = parseBody(reports[0]);
                assert.strictEqual(body.AppId, 'RelayApp', '报文应保留 AppId');
                assert.ok(findBuilder(body, 'relay.op'), '应包含埋点项');

                assert.strictEqual(relayTracer._isIgnoredName(SERVER + '/stardust/collect'), true, '上报地址应被自身埋点忽略');
            } finally {
                await relayTracer.stop();
            }
        });

        await test('中转模式离页冲刷使用 reportUrl 且不带令牌', async () => {
            const relayTracer = new BrowserTracer({
                mode: 'relay',
                appId: 'RelayBeaconApp',
                reportUrl: SERVER + '/stardust/collect',
            });
            try {
                relayTracer._token = 'relay-should-not-leak';
                const span = relayTracer.newSpan('relay.beacon');
                span.finish();
                beaconCalls.length = 0;
                fetchCalls.length = 0;
                relayTracer._beaconFlush();

                assert.strictEqual(beaconCalls.length, 0, '不应调用 sendBeacon');
                const reports = findCalls('/stardust/collect');
                assert.strictEqual(reports.length, 1, '应使用 fetch 上报一次');
                const call = reports[0];
                assert.strictEqual(call.url, SERVER + '/stardust/collect', '离页上报地址应为中转地址');
                assert.strictEqual(call.url.indexOf('Token='), -1, '中转模式 URL 不应携带令牌');
                assert.strictEqual(call.init.keepalive, true, '中转离页上报应使用 keepalive');
                assert.strictEqual(getHeaderValue(call.init.headers, 'Authorization'), null, '中转模式不应带 Authorization 头');
                assert.ok(findBuilder(parseBody(call), 'relay.beacon'), '中转离页报文应包含埋点项');
            } finally {
                await relayTracer.stop();
            }
        });

        await test('相对上报地址在直报模式按星尘地址展开，中转模式保持页面相对', () => {
            const direct = new BrowserTracer({ server: SERVER, appId: 'ResolveApp', reportUrl: '/Trace/Report' });
            assert.strictEqual(direct._reportUrl, SERVER + '/Trace/Report');

            const relay = new BrowserTracer({ mode: 'relay', appId: 'ResolveRelay', server: SERVER, reportUrl: '/stardust/collect' });
            assert.strictEqual(relay._reportUrl, '/stardust/collect');
        });

        await test('固定条数裁剪正常与异常样本，超出部分只累计次数', async () => {
            const capped = new BrowserTracer({ server: SERVER, appId: 'CapApp', autoInstrument: false, maxSamples: 1, maxErrors: 2, period: 120 });
            try {
                for (let i = 0; i < 5; i++) capped.newSpan('cap.normal').finish();
                for (let i = 0; i < 6; i++) {
                    const error = capped.newSpan('cap.error');
                    error.setError('boom-' + i);
                    error.finish();
                }

                fetchCalls.length = 0;
                await capped.flush();

                const reports = findCalls('/Trace/Report');
                assert.strictEqual(reports.length, 1, '应上报一次');
                const body = parseBody(reports[0]);
                const normal = findBuilder(body, 'cap.normal');
                const error = findBuilder(body, 'cap.error');
                assert.strictEqual(normal.Total, 5, '正常调用次数仍应完整累计');
                assert.strictEqual(normal.Samples.length, 1, '正常样本只保留固定 1 条');
                assert.strictEqual(error.Total, 6, '异常调用次数仍应完整累计');
                assert.strictEqual(error.Errors, 6, '错误数仍应完整累计');
                assert.strictEqual(error.ErrorSamples.length, 2, '异常样本只保留固定 2 条');
            } finally {
                await capped.stop();
            }
        });

        await test('令牌响应中的平台策略在首批采集前生效', async () => {
            const policyTracer = new BrowserTracer({
                server: SERVER,
                appId: 'PolicyApp',
                autoInstrument: false,
                period: 120,
                tokenProvider() {
                    return Promise.resolve({
                        token: 'policy-token',
                        expire: 600,
                        maxSamples: 2,
                        maxErrors: 1,
                        maxTagLength: 64,
                        excludes: ['/health*', 'web.vital.*'],
                    });
                },
            });
            try {
                await policyTracer.start();
                assert.strictEqual(policyTracer.maxSamples, 2, '正常条数应来自令牌响应');
                assert.strictEqual(policyTracer.maxErrors, 1, '异常条数应来自令牌响应');

                for (let i = 0; i < 4; i++) policyTracer.newSpan('policy.normal').finish();
                for (let i = 0; i < 3; i++) {
                    const error = policyTracer.newSpan('policy.error');
                    error.setError('boom');
                    error.finish();
                }
                const ignored = policyTracer.newSpan('GET /health/live');
                ignored.finish();

                fetchCalls.length = 0;
                await policyTracer.flush();
                const body = parseBody(findCalls('/Trace/Report')[0]);
                assert.strictEqual(findBuilder(body, 'policy.normal').Samples.length, 2);
                assert.strictEqual(findBuilder(body, 'policy.error').ErrorSamples.length, 1);
                assert.strictEqual(findBuilder(body, 'GET /health/live'), null, '平台排除项应按通配符丢弃埋点');
            } finally {
                await policyTracer.stop();
            }
        });

        await test('报文体超过平台上限时裁剪样本并保留统计', async () => {
            const tiny = new BrowserTracer({
                server: SERVER,
                appId: 'TinyBody',
                autoInstrument: false,
                enableMeter: false,
                maxSamples: 3,
                maxErrors: 3,
                maxTagLength: 1024,
                maxBodySize: 1200,
                period: 120,
            });
            try {
                const normal = tiny.newSpan('big.normal');
                normal.setTag('x'.repeat(900));
                normal.finish();
                const error = tiny.newSpan('big.error');
                error.setTag('y'.repeat(900));
                error.setError('boom');
                error.finish();

                fetchCalls.length = 0;
                await tiny.flush();
                const report = findCalls('/Trace/Report')[0];
                const body = parseBody(report);
                assert.ok(Buffer.byteLength(JSON.stringify(body), 'utf8') <= 1200, '裁剪后报文体不应超过平台上限');
                assert.strictEqual(findBuilder(body, 'big.normal').Total, 1, '正常统计不应丢失');
                assert.strictEqual(findBuilder(body, 'big.error').Errors, 1, '错误统计不应丢失');
            } finally {
                await tiny.stop();
            }
        });

        await test('excludes 支持新名称、通配符与旧名称别名', () => {
            const excluded = new BrowserTracer({ server: SERVER, appId: 'ExcludeApp', excludes: ['/health', 'web.vital.*'] });
            assert.strictEqual(excluded._isIgnoredName('GET /health'), true, '子串应命中');
            assert.strictEqual(excluded._isIgnoredName('web.vital.lcp'), true, '通配符应命中');
            assert.strictEqual(excluded._isIgnoredName('GET /users'), false, '无关埋点不应被忽略');
            assert.strictEqual(excluded._isIgnoredName('https://api.example.com/health/live'), true, '全 URL 应命中原路径子串');
            assert.strictEqual(excluded._isIgnoredName('vital:lcp', 'web.vital.lcp'), true, '旧版通配符应通过别名命中');
            assert.strictEqual(excluded._isIgnoredName('error:js', 'js.error'), false, '无关埋点的旧别名不应误伤');

            const modern = new BrowserTracer({ server: SERVER, appId: 'ExcludeNewApp', excludes: ['vital:*', 'error:resource'] });
            assert.strictEqual(modern._isIgnoredName('vital:lcp'), true, '新前缀通配符应命中');
            assert.strictEqual(modern._isIgnoredName('error:resource'), true, '新事件名应命中');
            assert.strictEqual(modern._isIgnoredName('error:js'), false, '未命中的新事件名不应忽略');
        });

        await test('ignoreUrls 命中的地址不生成埋点', () => {
            const ignored = new BrowserTracer({
                server: SERVER,
                appId: 'IgnoreApp',
                ignoreUrls: ['/health', /metrics/],
            });

            assert.strictEqual(ignored._isIgnoredName('https://api.example.com/health'), true);
            assert.strictEqual(ignored._isIgnoredName('https://api.example.com/metrics'), true);
            assert.strictEqual(ignored._isIgnoredName('https://api.example.com/users'), false);
        });

        await test('disabled 关闭指定自动埋点类别', () => {
            const disabled = new BrowserTracer({ server: SERVER, appId: 'DisabledApp', disabled: ['fetch', 'page'] });

            assert.strictEqual(disabled._isDisabled('fetch'), true);
            assert.strictEqual(disabled._isDisabled('PAGE'), true);
            assert.strictEqual(disabled._isDisabled('xhr'), false);
        });

        await test('Web Vitals 离页时汇总上报并支持关闭', async () => {
            const vitalsTracer = new BrowserTracer({ server: SERVER, appId: 'VitalsApp', period: 120 });
            try {
                await vitalsTracer.start();
                assert.ok(vitalsTracer._vitals, '应安装 Web Vitals 采集');

                performanceObservers.slice().forEach(function (observer) {
                    observer.emit('largest-contentful-paint', [{ startTime: 1234 }]);
                    observer.emit('layout-shift', [{ value: 0.05 }, { value: 0.5, hadRecentInput: true }]);
                    observer.emit('event', [{ duration: 180 }]);
                });

                vitalsTracer._emitWebVitals();
                fetchCalls.length = 0;
                await vitalsTracer.flush();

                const reports = findCalls('/Trace/Report');
                assert.strictEqual(reports.length, 1, '应上报一次');
                const body = parseBody(reports[0]);
                ['ttfb', 'fcp', 'lcp', 'cls', 'inp'].forEach(function (name) {
                    assert.ok(findBuilder(body, 'vital:' + name), '应包含 ' + name);
                });

                const cls = findBuilder(body, 'vital:cls');
                assert.strictEqual(cls.Samples[0].Tag, 'value=0.050;rating=good');
                const lcp = findBuilder(body, 'vital:lcp');
                assert.strictEqual(lcp.Samples[0].Tag, 'value=1234;rating=good');
            } finally {
                await vitalsTracer.stop();
            }

            const off = new BrowserTracer({ server: SERVER, appId: 'VitalsOff', enableWebVitals: false, period: 120 });
            try {
                await off.start();
                assert.strictEqual(off._vitals, null, '关闭后不应安装采集');
            } finally {
                await off.stop();
            }

            const disabled = new BrowserTracer({ server: SERVER, appId: 'VitalsDisabled', disabled: ['vitals'], period: 120 });
            try {
                await disabled.start();
                assert.strictEqual(disabled._vitals, null, 'disabled=vitals 时不应安装采集');
            } finally {
                await disabled.stop();
            }
        });

        await test('localStorage 不可用时回退到内存 clientId', async () => {
            const originalWindowStorage = fakeWindow.localStorage;
            const originalGlobalStorage = global.localStorage;
            const throwing = {
                getItem() {
                    throw new Error('denied');
                },
                setItem() {
                    throw new Error('denied');
                },
                removeItem() {
                    throw new Error('denied');
                },
            };
            fakeWindow.localStorage = throwing;
            global.localStorage = throwing;
            try {
                const temp = new BrowserTracer({ server: SERVER, appId: 'NoStorageApp' });
                assert.ok(/^browser@[0-9a-f]{32}$/.test(temp.clientId), '应回退生成内存 clientId');
            } finally {
                fakeWindow.localStorage = originalWindowStorage;
                global.localStorage = originalGlobalStorage;
            }
        });

        await test('bootstrap 拉取配置并在令牌响应中刷新平台采集策略', async () => {
            const originalWindowFetch = fakeWindow.fetch;
            const originalGlobalFetch = global.fetch;
            const calls = [];
            fakeWindow.fetch = function (url, init) {
                const text = String(url);
                calls.push({ url: text, init: init || {} });
                if (text === 'https://star.example.com:6600/stardust/browser-config') {
                    return Promise.resolve(jsonResponse({
                        code: 0,
                        data: {
                            appId: null,
                            server: 'https://star.example.com:6600',
                            release: '2.4.0',
                            tokenUrl: '/stardust/browser-token',
                            period: 90,
                            maxSamples: 1,
                            maxErrors: 10,
                            maxTagLength: 500,
                            requestTagLength: 300,
                            maxBodySize: 2048,
                            enableMeter: false,
                            excludes: ['/health', 'web.vital.*'],
                            tracePropagationTargets: [],
                        },
                    }));
                }
                if (text === 'https://star.example.com:6600/stardust/browser-token') {
                    return Promise.resolve(jsonResponse({
                        appId: 'BootApp',
                        token: 'boot-token',
                        expire: 600,
                        maxSamples: 2,
                        maxErrors: 5,
                        maxBodySize: 4096,
                        excludes: ['/health'],
                    }));
                }
                return Promise.resolve(jsonResponse({ code: 0, data: {} }));
            };
            global.fetch = fakeWindow.fetch;

            let booted = null;
            try {
                booted = await BrowserTracer.bootstrap({
                    appId: 'BootApp',
                    configUrl: 'https://star.example.com:6600/stardust/browser-config',
                    server: 'http://local-override',
                    version: '9.9.9',
                    autoInstrument: false,
                    period: 120,
                });

                assert.ok(booted, '应返回追踪器');
                assert.strictEqual(booted.appId, 'BootApp', '端点 appId 为空时保留本地 appId');
                assert.strictEqual(booted.server, 'https://star.example.com:6600');
                assert.strictEqual(booted.version, '2.4.0', 'release 应作为 version');
                assert.strictEqual(booted.period, 90, '配置端点周期应生效');
                assert.strictEqual(booted.maxSamples, 2, '令牌响应的正常条数应覆盖配置值');
                assert.strictEqual(booted.maxErrors, 5, '令牌响应的异常条数应覆盖配置值');
                assert.strictEqual(booted.maxTagLength, 500);
                assert.strictEqual(booted.requestTagLength, 300);
                assert.strictEqual(booted.maxBodySize, 4096, '令牌响应的报文体上限应覆盖配置值');
                assert.strictEqual(booted.enableMeter, false, '配置端点可关闭性能信息');
                assert.deepStrictEqual(booted.excludes, ['/health'], '令牌响应的排除项应覆盖配置值');
                assert.strictEqual(booted._token, 'boot-token', 'bootstrap 应申请并缓存令牌');
                assert.strictEqual(calls[0].url, 'https://star.example.com:6600/stardust/browser-config');

                const tokenCall = calls.filter(function (call) {
                    return call.url === 'https://star.example.com:6600/stardust/browser-token';
                })[0];
                assert.ok(tokenCall, '相对 tokenUrl 应按配置端点地址解析');
                assert.strictEqual(tokenCall.init.method, 'POST');
                assert.deepStrictEqual(JSON.parse(tokenCall.init.body), { appId: 'BootApp' });

                const span = BrowserTracer.captureException(new Error('boot fail'), { tag: 'stage=boot' });
                assert.ok(span, 'bootstrap 后 captureException 可用');
                assert.strictEqual(span.name, 'error:js', 'captureException 应使用 error:js 名称');
                assert.strictEqual(fakeWindow.Stardust.tracer, booted);
                assert.strictEqual(fakeWindow.Stardust.bootstrap, BrowserTracer.bootstrap);
            } finally {
                if (booted) await booted.stop();
                fakeWindow.fetch = originalWindowFetch;
                global.fetch = originalGlobalFetch;
            }
        });

        await test('bootstrap 只传 appId 与 server 时使用固定配置和令牌地址', async () => {
            const originalWindowFetch = fakeWindow.fetch;
            const originalGlobalFetch = global.fetch;
            const calls = [];
            fakeWindow.fetch = function (url, init) {
                const text = String(url);
                calls.push({ url: text, init: init || {} });
                if (text === 'https://star.example.com:6600/stardust/browser-config?appId=FixedApp') {
                    return Promise.resolve(jsonResponse({ code: 0, data: { maxSamples: 2 } }));
                }
                if (text === 'https://star.example.com:6600/stardust/browser-token') {
                    return Promise.resolve(jsonResponse({ code: 0, data: { token: 'fixed-token', expire: 600, maxErrors: 4, excludes: ['/health'] } }));
                }
                return Promise.resolve(jsonResponse({ code: 0, data: {} }));
            };
            global.fetch = fakeWindow.fetch;

            let booted = null;
            try {
                booted = await BrowserTracer.bootstrap({
                    appId: 'FixedApp',
                    server: 'https://star.example.com:6600/',
                    autoInstrument: false,
                    period: 120,
                });

                assert.strictEqual(calls[0].url, 'https://star.example.com:6600/stardust/browser-config?appId=FixedApp');
                const tokenCall = calls.filter(function (call) {
                    return call.url === 'https://star.example.com:6600/stardust/browser-token';
                })[0];
                assert.ok(tokenCall, '应使用固定令牌地址');
                assert.deepStrictEqual(JSON.parse(tokenCall.init.body), { appId: 'FixedApp' });
                assert.strictEqual(booted._token, 'fixed-token');
                assert.strictEqual(booted.maxSamples, 2, '配置端点的策略应生效');
                assert.strictEqual(booted.maxErrors, 4, '令牌响应的策略应生效');
                assert.deepStrictEqual(booted.excludes, ['/health']);
            } finally {
                if (booted) await booted.stop();
                fakeWindow.fetch = originalWindowFetch;
                global.fetch = originalGlobalFetch;
            }
        });

        await test('bootstrap 支持配置端点切换中转且不申请令牌', async () => {
            const originalWindowFetch = fakeWindow.fetch;
            const originalGlobalFetch = global.fetch;
            const calls = [];
            fakeWindow.fetch = function (url, init) {
                const text = String(url);
                calls.push({ url: text, init: init || {} });
                if (text === 'https://example.com/stardust/browser-config') {
                    return Promise.resolve(jsonResponse({
                        appId: 'RelayBoot',
                        mode: 'relay',
                        reportUrl: '/stardust/collect',
                        tokenUrl: '/stardust/browser-token',
                    }));
                }
                return Promise.resolve(jsonResponse({ code: 0, data: {} }));
            };
            global.fetch = fakeWindow.fetch;

            let booted = null;
            try {
                booted = await BrowserTracer.bootstrap({
                    appId: 'RelayBoot',
                    configUrl: '/stardust/browser-config',
                    autoInstrument: false,
                    period: 120,
                });

                assert.strictEqual(booted.relay, true);
                assert.strictEqual(booted.mode, 'relay');
                assert.strictEqual(booted.reportUrl, '/stardust/collect');
                assert.strictEqual(booted._tokenProvider, null);
                assert.ok(!calls.some(function (call) {
                    return call.url.indexOf('browser-token') !== -1;
                }), '中转模式不应申请星尘令牌');
                assert.strictEqual(calls[0].url, 'https://example.com/stardust/browser-config', '相对配置地址应按页面地址解析');
            } finally {
                if (booted) await booted.stop();
                fakeWindow.fetch = originalWindowFetch;
                global.fetch = originalGlobalFetch;
            }
        });

        await test('bootstrap 配置端点失败时回退本地配置并用 server 解析令牌地址', async () => {
            const originalWindowFetch = fakeWindow.fetch;
            const originalGlobalFetch = global.fetch;
            const calls = [];
            fakeWindow.fetch = function (url, init) {
                const text = String(url);
                calls.push({ url: text, init: init || {} });
                if (text === 'https://example.com/stardust/browser-config') {
                    return Promise.resolve(jsonResponse({ code: 500, message: 'down' }, 500));
                }
                if (text === 'https://star.example.com:6600/stardust/browser-token') {
                    return Promise.resolve(jsonResponse({
                        code: 0,
                        data: {
                            token: 'fallback-token',
                            expire: 300,
                            maxSamples: 4,
                            maxErrors: 6,
                            excludes: ['/metrics'],
                        },
                    }));
                }
                return Promise.resolve(jsonResponse({ code: 0, data: {} }));
            };
            global.fetch = fakeWindow.fetch;

            let booted = null;
            try {
                booted = await BrowserTracer.bootstrap({
                    appId: 'FallbackBoot',
                    configUrl: '/stardust/browser-config',
                    server: 'https://star.example.com:6600',
                    tokenUrl: '/stardust/browser-token',
                    disabled: ['page'],
                    autoInstrument: false,
                    period: 120,
                });

                assert.ok(booted, '配置端点失败仍应启动');
                assert.strictEqual(booted.server, 'https://star.example.com:6600');
                assert.deepStrictEqual(booted.disabled, ['page']);
                assert.strictEqual(booted.maxSamples, 4, '配置端点失败时仍应应用令牌响应中的正常条数');
                assert.strictEqual(booted.maxErrors, 6, '配置端点失败时仍应应用令牌响应中的异常条数');
                assert.deepStrictEqual(booted.excludes, ['/metrics']);
                assert.strictEqual(booted._token, 'fallback-token', '应兼容 { code, data } 包装的令牌响应');
                assert.strictEqual(calls[0].url, 'https://example.com/stardust/browser-config');
                assert.ok(calls.some(function (call) {
                    return call.url === 'https://star.example.com:6600/stardust/browser-token';
                }), '无配置端点时应按 server 解析相对令牌地址');
            } finally {
                if (booted) await booted.stop();
                fakeWindow.fetch = originalWindowFetch;
                global.fetch = originalGlobalFetch;
            }
        });

        await test('init 保持同步返回追踪器', async () => {
            const syncTracer = BrowserTracer.init({
                server: SERVER,
                appId: 'SyncInitApp',
                secret: 'browser-secret',
                autoInstrument: false,
                period: 120,
                heartbeatPeriod: 120,
            });
            try {
                assert.ok(syncTracer instanceof BrowserTracer);
                assert.strictEqual(typeof syncTracer.then, 'undefined', 'init 不应返回 Promise');
            } finally {
                await syncTracer.stop();
            }
        });
    } finally {
        await tracer.stop();
    }
}

const guard = setTimeout(() => {
    console.error('❌ 浏览器测试超时');
    process.exit(1);
}, 30000);

main().then(() => {
    clearTimeout(guard);
    console.log('\n' + '='.repeat(50));
    console.log(`浏览器测试完成: ${passed} 通过, ${failed} 失败`);
    console.log('='.repeat(50));
    if (failed > 0) process.exit(1);
}, (err) => {
    clearTimeout(guard);
    console.error(err && err.stack ? err.stack : err);
    process.exit(1);
});
