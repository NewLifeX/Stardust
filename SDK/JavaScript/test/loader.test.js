/**
 * Stardust Browser Loader 测试。
 */

'use strict';

const assert = require('assert');
const loader = require('../src/loader');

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

function fakeScript(attributes, src) {
    return {
        src: src || '',
        getAttribute(name) {
            return Object.prototype.hasOwnProperty.call(attributes, name) ? attributes[name] : null;
        }
    };
}

function fakeDocument(meta) {
    return {
        querySelector(selector) {
            if (meta && selector.indexOf('stardust-traceparent') !== -1) {
                return { getAttribute: () => meta };
            }
            return null;
        }
    };
}

async function main() {
    await test('readConfig 读取 data-* 与 meta traceparent', () => {
        const script = fakeScript(
            {
                'data-stardust-app': 'MyWeb',
                'data-stardust-app-name': '我的网站',
                'data-stardust-server': 'http://star.example.com:6600',
                'data-stardust-config': '/stardust/browser-config',
                'data-stardust-token': '/stardust/token',
                'data-stardust-release': '1.2.3',
                'data-stardust-debug': 'true',
                'data-stardust-auto-instrument': 'false'
            },
            'https://cdn.example.com/stardust/loader.js'
        );
        const config = loader.readConfig(script, fakeDocument('00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01'));

        assert.strictEqual(config.appId, 'MyWeb');
        assert.strictEqual(config.appName, '我的网站');
        assert.strictEqual(config.server, 'http://star.example.com:6600');
        assert.strictEqual(config.configUrl, '/stardust/browser-config');
        assert.strictEqual(config.tokenUrl, '/stardust/token');
        assert.strictEqual(config.version, '1.2.3');
        assert.strictEqual(config.debug, true);
        assert.strictEqual(config.autoInstrument, false);
        assert.strictEqual(config.traceparent, '00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01');

        const legacy = loader.readConfig(fakeScript({ 'data-app-id': 'Legacy' }), fakeDocument(null));
        assert.strictEqual(legacy.appId, 'Legacy', '应兼容旧 data-app-id 属性');

        const direct = loader.readConfig(
            fakeScript({
                'data-stardust-app': 'MyWeb',
                'data-stardust-token-value': 'short-token',
                'data-stardust-expire': '300'
            }),
            fakeDocument(null)
        );
        assert.strictEqual(direct.token, 'short-token', '应支持直接配置短期 Token');
        assert.strictEqual(direct.expire, '300', '应支持配置令牌有效期');
    });

    await test('resolveSrc 默认替换为同目录 browser.js', () => {
        assert.strictEqual(
            loader.resolveSrc({ scriptSrc: 'https://cdn.example.com/stardust/loader.js?v=1' }),
            'https://cdn.example.com/stardust/browser.js?v=1'
        );
        assert.strictEqual(loader.resolveSrc({ src: '/custom/browser.js' }), '/custom/browser.js');
    });

    await test('mergeConfig 后端配置覆盖 data-* 配置', () => {
        const merged = loader.mergeConfig(
            { appId: 'A', server: 'http://old', debug: true },
            { server: 'http://new', version: '2.0.0' }
        );
        assert.strictEqual(merged.appId, 'A');
        assert.strictEqual(merged.server, 'http://new');
        assert.strictEqual(merged.version, '2.0.0');
        assert.strictEqual(merged.debug, true);
    });

    await test('start 创建 tracer、注入初始 traceparent 与 tokenProvider', async () => {
        let captured = null;
        let tokenRequest = null;
        const fakeTracer = {
            started: false,
            start() { this.started = true; }
        };
        const root = {
            fetch(url, options) {
                tokenRequest = { url: url, options: options };
                return Promise.resolve({
                    ok: true,
                    json() { return Promise.resolve({ code: 0, data: { token: 'tk', expire: 7200 } }); }
                });
            },
            Stardust: {
                createTracer(options) {
                    captured = options;
                    return fakeTracer;
                }
            }
        };

        const tracer = loader.start(root, {
            appId: 'MyWeb',
            server: 'http://star.example.com:6600',
            version: '1.2.3',
            traceparent: '00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01',
            tracePropagationTargets: 'https://api.example.com, https://other.example.com',
            tokenUrl: '/stardust/token'
        });

        assert.strictEqual(tracer, fakeTracer);
        assert.strictEqual(root.Stardust.tracer, fakeTracer);
        assert.strictEqual(fakeTracer.started, true);
        assert.strictEqual(captured.appId, 'MyWeb');
        assert.strictEqual(captured.initialTraceparent, '00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01');
        assert.deepStrictEqual(captured.tracePropagationTargets, ['https://api.example.com', 'https://other.example.com']);
        const token = await captured.tokenProvider({ appId: 'MyWeb' });
        assert.deepStrictEqual(token, { token: 'tk', expire: 7200 });

        // 与服务端契约对齐：POST + JSON 报文携带 appId
        assert.strictEqual(tokenRequest.url, '/stardust/token');
        assert.strictEqual(tokenRequest.options.method, 'POST');
        assert.strictEqual(tokenRequest.options.headers['Content-Type'], 'application/json');
        assert.deepStrictEqual(JSON.parse(tokenRequest.options.body), { appId: 'MyWeb' });
    });

    await test('bootstrap 使用配置端点并只启动一次', async () => {
        let creates = 0;
        const fakeTracer = { start() {} };
        const root = {
            fetch(url) {
                assert.strictEqual(url, '/stardust/browser-config');
                return Promise.resolve({
                    ok: true,
                    json() {
                        return Promise.resolve({
                            code: 0,
                            data: { appId: 'MyWeb', server: 'http://star.example.com:6600', token: 'tk', expire: 7200 }
                        });
                    }
                });
            },
            Stardust: {
                createTracer() {
                    creates++;
                    return fakeTracer;
                }
            }
        };
        const doc = {
            currentScript: fakeScript({ 'data-config-url': '/stardust/browser-config' }),
            querySelector() { return null; }
        };

        const first = await loader.bootstrap(root, doc);
        const second = await loader.bootstrap(root, doc);

        assert.strictEqual(first, fakeTracer);
        assert.strictEqual(second, fakeTracer);
        assert.strictEqual(creates, 1);
    });

    await test('配置端点失败时回退到 data-stardust-*', async () => {
        let captured = null;
        const fakeTracer = { start() {} };
        const root = {
            fetch() { return Promise.reject(new Error('offline')); },
            Stardust: {
                createTracer(options) {
                    captured = options;
                    return fakeTracer;
                }
            }
        };
        const doc = {
            currentScript: fakeScript({
                'data-stardust-app': 'FallbackApp',
                'data-stardust-config': '/stardust/browser-config',
                'data-stardust-server': 'http://star.example.com:6600'
            }),
            querySelector() { return null; }
        };

        const tracer = await loader.bootstrap(root, doc);
        assert.strictEqual(tracer, fakeTracer);
        assert.strictEqual(captured.appId, 'FallbackApp');
        assert.strictEqual(captured.server, 'http://star.example.com:6600');
    });

    await test('配置端点跨域时令牌地址跟随配置端点解析', async () => {
        let captured = null;
        let tokenRequestUrl = null;
        const fakeTracer = { start() {} };
        const root = {
            location: { href: 'https://www.example.com/app/' },
            fetch(url) {
                if (url === 'https://star.example.com:6600/stardust/browser-config') {
                    return Promise.resolve({
                        ok: true,
                        json() {
                            return Promise.resolve({
                                code: 0,
                                data: {
                                    appId: 'MyWeb',
                                    server: 'https://star.example.com:6600',
                                    tokenUrl: '/stardust/browser-token'
                                }
                            });
                        }
                    });
                }

                tokenRequestUrl = url;
                return Promise.resolve({
                    ok: true,
                    json() { return Promise.resolve({ code: 0, data: { token: 'tk', expire: 600 } }); }
                });
            },
            Stardust: {
                createTracer(options) {
                    captured = options;
                    return fakeTracer;
                }
            }
        };
        const doc = {
            currentScript: fakeScript({ 'data-config-url': 'https://star.example.com:6600/stardust/browser-config' }),
            querySelector() { return null; }
        };

        await loader.bootstrap(root, doc);
        const token = await captured.tokenProvider({ appId: 'MyWeb' });

        assert.strictEqual(token.token, 'tk');
        assert.strictEqual(tokenRequestUrl, 'https://star.example.com:6600/stardust/browser-token');
    });

    await test('readConfig 读取中转模式与上报地址', () => {
        const config = loader.readConfig(
            fakeScript({
                'data-stardust-app': 'MyWeb',
                'data-stardust-mode': 'relay',
                'data-stardust-report': '/stardust/collect'
            }),
            fakeDocument(null)
        );

        assert.strictEqual(config.mode, 'relay');
        assert.strictEqual(config.report, '/stardust/collect');
    });

    await test('start 在中转模式不创建 tokenProvider', () => {
        let captured = null;
        const fakeTracer = { start() {} };
        const root = {
            Stardust: {
                createTracer(options) {
                    captured = options;
                    return fakeTracer;
                }
            }
        };

        loader.start(root, {
            appId: 'MyWeb',
            mode: 'relay',
            report: '/stardust/collect',
            tokenUrl: '/stardust/browser-token'
        });

        assert.strictEqual(captured.mode, 'relay');
        assert.strictEqual(captured.reportUrl, '/stardust/collect');
        assert.strictEqual(captured.tokenProvider, undefined, '中转模式不应申请星尘令牌');
    });

    await test('配置端点可把接入模式切换为中转', async () => {
        let captured = null;
        const fakeTracer = { start() {} };
        const root = {
            fetch() {
                return Promise.resolve({
                    ok: true,
                    json() {
                        return Promise.resolve({
                            code: 0,
                            data: {
                                appId: 'MyWeb',
                                mode: 'relay',
                                reportUrl: '/stardust/collect',
                                tokenUrl: '/stardust/browser-token'
                            }
                        });
                    }
                });
            },
            Stardust: {
                createTracer(options) {
                    captured = options;
                    return fakeTracer;
                }
            }
        };
        const doc = {
            currentScript: fakeScript({ 'data-config-url': '/stardust/browser-config' }),
            querySelector() { return null; }
        };

        await loader.bootstrap(root, doc);

        assert.strictEqual(captured.mode, 'relay');
        assert.strictEqual(captured.reportUrl, '/stardust/collect');
        assert.strictEqual(captured.tokenProvider, undefined);
    });

    await test('readConfig 读取采样、忽略与关闭项', () => {
        const config = loader.readConfig(
            fakeScript({
                'data-stardust-app': 'MyWeb',
                'data-stardust-sample': '0.25',
                'data-stardust-ignore': '/health,/metrics',
                'data-stardust-disabled': 'page,route'
            }),
            fakeDocument(null)
        );

        assert.strictEqual(config.sampleRate, '0.25');
        assert.strictEqual(config.ignore, '/health,/metrics');
        assert.strictEqual(config.disabled, 'page,route');
    });

    await test('start 把采样、忽略与关闭项传给追踪器', () => {
        let captured = null;
        const fakeTracer = { start() {} };
        const root = {
            Stardust: {
                createTracer(options) {
                    captured = options;
                    return fakeTracer;
                }
            }
        };

        loader.start(root, {
            appId: 'MyWeb',
            sampleRate: '0.5',
            ignore: '/health',
            disabled: 'fetch,page',
            server: 'http://star.example.com:6600',
            token: 'tk'
        });

        assert.strictEqual(captured.sampleRate, '0.5');
        assert.strictEqual(captured.ignoreUrls, '/health');
        assert.strictEqual(captured.disabled, 'fetch,page');
    });

    await test('readConfig 与 start 支持 Web Vitals 开关', () => {
        const off = loader.readConfig(fakeScript({ 'data-stardust-app': 'A', 'data-stardust-vitals': 'false' }), fakeDocument(null));
        assert.strictEqual(off.vitals, false);

        const on = loader.readConfig(fakeScript({ 'data-stardust-app': 'A', 'data-stardust-vitals': 'true' }), fakeDocument(null));
        assert.strictEqual(on.vitals, true);

        let captured = null;
        const fakeTracer = { start() {} };
        const root = {
            Stardust: {
                createTracer(options) {
                    captured = options;
                    return fakeTracer;
                }
            }
        };

        loader.start(root, { appId: 'A', vitals: false, token: 'tk' });
        assert.strictEqual(captured.enableWebVitals, false);
    });

    await test('currentScript 为空时查找带配置标记的 script，不取最后一个', async () => {
        let captured = null;
        const fakeTracer = { start() {} };
        const doc = {
            currentScript: null,
            getElementsByTagName(name) {
                if (name !== 'script') return [];
                return [
                    fakeScript({ 'data-stardust-app': 'HeaderApp' }),
                    fakeScript({
                        'data-stardust-app': 'DeferredApp',
                        'data-stardust-server': 'http://star.example.com:6600',
                        'data-stardust-token-value': 'short-token'
                    }),
                    fakeScript({ 'data-src': '/app.js' }),
                    fakeScript({})
                ];
            },
            querySelector() { return null; }
        };
        const root = {
            Stardust: {
                createTracer(options) {
                    captured = options;
                    return fakeTracer;
                }
            }
        };

        const tracer = await loader.bootstrap(root, doc);
        assert.strictEqual(tracer, fakeTracer);
        assert.strictEqual(captured.appId, 'DeferredApp', '应取带配置标记的 script');
        assert.strictEqual(captured.server, 'http://star.example.com:6600');
    });

    await test('currentScript 为空时兼容 data-app-id / data-config-url 标记', async () => {
        let captured = null;
        const fakeTracer = { start() {} };
        const root = {
            fetch(url) {
                assert.strictEqual(url, '/stardust/browser-config');
                return Promise.resolve({
                    ok: true,
                    json() {
                        return Promise.resolve({
                            code: 0,
                            data: { appId: 'LegacyDeferred', server: 'http://star.example.com:6600', token: 'tk' }
                        });
                    }
                });
            },
            Stardust: {
                createTracer(options) {
                    captured = options;
                    return fakeTracer;
                }
            }
        };
        const doc = {
            currentScript: null,
            getElementsByTagName(name) {
                return name === 'script'
                    ? [fakeScript({ 'data-app-id': 'LegacyDeferred' }), fakeScript({ 'data-config-url': '/stardust/browser-config' }), fakeScript({})]
                    : [];
            },
            querySelector() { return null; }
        };

        const tracer = await loader.bootstrap(root, doc);
        assert.strictEqual(tracer, fakeTracer);
        assert.strictEqual(captured.appId, 'LegacyDeferred');
        assert.strictEqual(captured.server, 'http://star.example.com:6600');
    });

    await test('mergeConfig 端点空值不覆盖本地显式配置', () => {
        const merged = loader.mergeConfig(
            { appId: 'A', server: 'http://local', sampleRate: '0.2', disabled: 'fetch', version: '1.0.0' },
            { appId: null, server: '', sampleRate: 0.5, ignoreUrls: [], disabled: [], release: '2.0.0' }
        );

        assert.strictEqual(merged.appId, 'A');
        assert.strictEqual(merged.server, 'http://local');
        assert.strictEqual(merged.sampleRate, 0.5, '非空远端值仍应覆盖');
        assert.strictEqual(merged.disabled, 'fetch');
        assert.strictEqual(merged.ignoreUrls, undefined);
        assert.strictEqual(merged.release, '2.0.0');
        assert.strictEqual(merged.version, '2.0.0', '远端 release 应覆盖本地 version');
    });

    await test('start 支持配置端点的 release 字段作为版本', () => {
        let captured = null;
        const root = {
            Stardust: {
                createTracer(options) {
                    captured = options;
                    return { start() {} };
                }
            }
        };

        loader.start(root, { appId: 'A', release: '2.0.0', token: 'tk' });
        assert.strictEqual(captured.version, '2.0.0');
    });

    console.log('\n==================================================');
    console.log(`Loader 测试完成: ${passed} 通过, ${failed} 失败`);
    console.log('==================================================');

    if (failed > 0) process.exit(1);
}

main().catch((err) => {
    console.error(err);
    process.exit(1);
});
