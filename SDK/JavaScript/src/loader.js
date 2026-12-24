/**
 * Stardust Browser Loader
 *
 * 一行接入的浏览器引导脚本。读取自身 <script> 标签上的 data-* 配置，
 * 动态加载 browser.js，然后创建并启动 Stardust 追踪器。
 *
 * 推荐用法：
 * <script src="https://cdn.example.com/stardust/loader.js"
 *         data-app-id="MyWeb"
 *         data-config-url="/stardust/browser-config"
 *         defer></script>
 *
 * 所有配置都来自公开的 data-* 属性或后端配置端点，不要在页面中写 secret。
 */
(function (root, factory) {
    'use strict';

    var api = factory();

    if (typeof module === 'object' && module.exports) {
        module.exports = api;
        return;
    }

    api.bootstrap(root, root && root.document);
})(typeof globalThis !== 'undefined' ? globalThis : (typeof window !== 'undefined' ? window : this), function () {
    'use strict';

    var META_TRACEPARENT = 'stardust-traceparent';

    /**
     * 判断 script 是否带 loader 配置标记。
     * @param {Object} script script 元素
     * @returns {Boolean} 是否带配置
     */
    function hasLoaderConfig(script) {
        if (!script || typeof script.getAttribute !== 'function') return false;
        var names = ['data-stardust-app', 'data-stardust-config', 'data-app-id', 'data-config-url'];
        for (var i = 0; i < names.length; i++) {
            var value = script.getAttribute(names[i]);
            if (value !== null && value !== undefined && value !== '') return true;
        }
        return false;
    }

    /**
     * 读取 loader 所在的 script 标签。defer/async 下 currentScript 可能为空，
     * 此时从后向前查找带 data-stardust-app/data-stardust-config 的脚本，
     * 避免页面后面的其它 script 导致取错配置。
     * @param {Object} doc document
     * @returns {Object|null} script 元素
     */
    function currentScript(doc) {
        if (!doc) return null;
        if (doc.currentScript) return doc.currentScript;

        var scripts = doc.getElementsByTagName ? doc.getElementsByTagName('script') : null;
        if (!scripts || scripts.length === 0) return null;

        for (var i = scripts.length - 1; i >= 0; i--) {
            if (hasLoaderConfig(scripts[i])) return scripts[i];
        }

        // 没有配置标记时，优先找 src 指向 loader.js 的脚本
        for (var j = scripts.length - 1; j >= 0; j--) {
            var src = scripts[j] && scripts[j].src ? String(scripts[j].src) : '';
            if (/loader\.js(\?.*)?$/i.test(src)) return scripts[j];
        }

        return scripts[scripts.length - 1];
    }

    /**
     * 读取 script 上的配置。
     * @param {Object} script script 元素
     * @param {Object} doc document
     * @returns {Object} 配置
     */
    function readConfig(script, doc) {
        var get = function (name, legacy) {
            var value = script && script.getAttribute ? script.getAttribute('data-stardust-' + name) : null;
            if ((value === null || value === undefined || value === '') && legacy && script && script.getAttribute) {
                value = script.getAttribute('data-' + legacy);
            }
            return value === null || value === undefined || value === '' ? null : String(value);
        };
        var bool = function (name, legacy, fallback) {
            var value = get(name, legacy);
            if (value === null) return fallback;
            return value === '1' || value === 'true' || value === 'yes';
        };

        var traceparent = get('traceparent');
        if (!traceparent) {
            var meta = doc && doc.querySelector ? doc.querySelector('meta[name="' + META_TRACEPARENT + '"], meta[name="traceparent"]') : null;
            if (meta && meta.getAttribute) traceparent = meta.getAttribute('content');
        }

        return {
            appId: get('app', 'app-id'),
            appName: get('app-name'),
            server: get('server'),
            mode: get('mode'),
            report: get('report'),
            configUrl: get('config', 'config-url'),
            token: get('token-value'),
            tokenUrl: get('token', 'token-url'),
            expire: get('expire'),
            version: get('release', 'version'),
            environment: get('env'),
            period: get('period'),
            maxSamples: get('max-samples'),
            maxErrors: get('max-errors'),
            maxTagLength: get('max-tag-length'),
            requestTagLength: get('request-tag-length'),
            maxBodySize: get('max-body-size'),
            excludes: get('excludes'),
            ignore: get('ignore'),
            disabled: get('disabled'),
            vitals: bool('vitals', null, null),
            tracePropagationTargets: get('trace-targets'),
            debug: bool('debug', null, false),
            autoInstrument: bool('auto-instrument', null, true),
            traceparent: traceparent,
            src: get('src'),
            scriptSrc: script && script.src ? String(script.src) : ''
        };
    }

    /**
     * 计算 browser.js 地址。默认与 loader.js 同目录。
     * @param {Object} config 配置
     * @returns {String} browser.js 地址
     */
    function resolveSrc(config) {
        if (config && config.src) return config.src;
        var src = config && config.scriptSrc ? String(config.scriptSrc) : '';
        if (!src) return 'browser.js';

        return src.replace(/loader\.js(\?.*)?$/i, function (match, query) {
            return 'browser.js' + (query || '');
        });
    }

    /**
     * 把后端配置端点的返回值归一化为 tracer 配置。
     * @param {Object} config 当前配置
     * @param {Object} remote 后端配置
     * @returns {Object} 合并后的配置
     */
    function mergeConfig(config, remote) {
        var merged = {};
        var key;
        if (config) {
            for (key in config) {
                if (Object.prototype.hasOwnProperty.call(config, key)) merged[key] = config[key];
            }
        }
        if (remote && typeof remote === 'object') {
            for (key in remote) {
                if (!Object.prototype.hasOwnProperty.call(remote, key)) continue;

                // 端点返回的空值（null、空串、空数组）表示未配置，不能覆盖页面上的显式配置
                var value = remote[key];
                if (value === null || value === undefined || value === '') continue;
                if (Object.prototype.toString.call(value) === '[object Array]' && value.length === 0) continue;
                merged[key] = value;
            }
            // 配置端点用 release 表达版本；远端 release 应覆盖页面上的 version/release
            if ((remote.version === null || remote.version === undefined || remote.version === '') &&
                typeof remote.release === 'string' && remote.release) {
                merged.version = remote.release;
            }
        }
        return merged;
    }

    /**
     * 把相对地址解析为绝对地址。
     * @param {Object} root window
     * @param {String} url 待解析地址
     * @param {String} base 基准地址
     * @returns {String} 绝对地址；已是绝对地址或解析失败时返回原值
     */
    function absoluteUrl(root, url, base) {
        if (!url) return url;
        if (/^[a-z][a-z0-9+.-]*:/i.test(url) || url.indexOf('//') === 0) return url;

        var baseUrl = base || (root && root.location ? root.location.href : '') || '';
        try {
            var URLCtor = (root && root.URL) || (typeof URL === 'function' ? URL : null);
            if (URLCtor && baseUrl) return new URLCtor(url, baseUrl).toString();
        } catch (err) {
            // 解析失败时回退为原值，由浏览器按页面地址解析
        }
        return url;
    }

    /**
     * 拉取后端配置。兼容统一响应 { code, data } 与直接对象。
     * @param {Object} root window
     * @param {String} url 配置地址
     * @returns {Promise<Object>} 配置
     */
    function fetchConfig(root, url) {
        var fetchImpl = root && typeof root.fetch === 'function' ? root.fetch : null;
        if (!fetchImpl) return Promise.reject(new Error('fetch is not available'));

        return fetchImpl(url, { credentials: 'same-origin' }).then(function (response) {
            if (!response || !response.ok) throw new Error('stardust config HTTP ' + (response && response.status));
            return response.json();
        }).then(function (body) {
            if (body && typeof body === 'object' && Object.prototype.hasOwnProperty.call(body, 'code')) {
                if (Number(body.code) !== 0) throw new Error(body.message || 'stardust config error');
                return body.data || {};
            }
            return body || {};
        });
    }

    /**
     * 创建并启动追踪器。
     * @param {Object} root window
     * @param {Object} config 配置
     * @returns {Object} tracer
     */
    function start(root, config) {
        if (!root || !config || !config.appId) throw new Error('stardust appId is required');
        if (root.__stardustTracer) return root.__stardustTracer;
        if (!root.Stardust || typeof root.Stardust.createTracer !== 'function') {
            throw new Error('stardust browser SDK is not loaded');
        }

        var targets = config.tracePropagationTargets;
        if (typeof targets === 'string') {
            targets = targets.split(',').map(function (item) {
                return String(item).replace(/^\s+|\s+$/g, '');
            }).filter(function (item) {
                return !!item;
            });
        }

        var options = {
            appId: config.appId,
            appName: config.appName || undefined,
            server: config.server || undefined,
            version: config.version || config.release || undefined,
            debug: config.debug === true,
            autoInstrument: config.autoInstrument !== false,
            tracePropagationTargets: targets,
            initialTraceparent: config.traceparent || undefined
        };

        if (config.mode) options.mode = String(config.mode);
        var reportUrl = config.report || config.reportUrl;
        if (reportUrl) options.reportUrl = String(reportUrl);
        if (config.credentials) options.credentials = String(config.credentials);
        if (config.ignoreUrls || config.ignore) options.ignoreUrls = config.ignoreUrls || config.ignore;
        if (config.disabled) options.disabled = config.disabled;
        if (config.enableWebVitals !== undefined && config.enableWebVitals !== null) options.enableWebVitals = config.enableWebVitals !== false;
        else if (config.vitals !== undefined && config.vitals !== null) options.enableWebVitals = config.vitals !== false;
        if (config.enableMeter !== undefined && config.enableMeter !== null && config.enableMeter !== '')
            options.enableMeter = config.enableMeter !== false && config.enableMeter !== 'false' && Number(config.enableMeter) !== 0;

        var optionalKeys = ['period', 'maxSamples', 'maxErrors', 'maxTagLength', 'requestTagLength', 'maxBodySize', 'timeout', 'excludes'];
        for (var i = 0; i < optionalKeys.length; i++) {
            var key = optionalKeys[i];
            if (config[key] !== undefined && config[key] !== null && config[key] !== '') options[key] = config[key];
        }

        var relay = String(config.mode || '').toLowerCase() === 'relay';
        var tokenUrl = config.tokenUrl;

        // 中转模式不申请星尘令牌，由应用后端负责鉴权与转发
        if (!relay) {
            if (tokenUrl) {
                // 与服务端 POST /stardust/browser-token 契约对齐：JSON 报文携带 appId
                options.tokenProvider = function (info) {
                    var appId = (info && info.appId) || config.appId;
                    return root.fetch(tokenUrl, {
                        method: 'POST',
                        credentials: 'same-origin',
                        headers: { 'Content-Type': 'application/json' },
                        body: JSON.stringify({ appId: appId })
                    }).then(function (response) {
                        if (!response || !response.ok) throw new Error('stardust token HTTP ' + (response && response.status));
                        return response.json();
                    }).then(function (body) {
                        if (body && typeof body === 'object' && Object.prototype.hasOwnProperty.call(body, 'code')) {
                            if (Number(body.code) !== 0) throw new Error(body.message || 'stardust token error');
                            body = body.data || {};
                        }
                        return body || {};
                    });
                };
            } else if (config.token) {
                options.tokenProvider = function () {
                    return { token: config.token, expire: config.expire };
                };
            }
        }

        var tracer = root.Stardust.createTracer(options);
        tracer.start();
        root.__stardustTracer = tracer;
        try {
            root.Stardust.tracer = tracer;
        } catch (err) {
            // 忽略只读全局对象
        }
        return tracer;
    }

    /**
     * 动态加载 browser.js。
     * @param {Object} doc document
     * @param {String} src 地址
     * @returns {Promise<void>} 完成
     */
    function loadBrowser(doc, src) {
        return new Promise(function (resolve, reject) {
            if (!doc || !doc.createElement) {
                reject(new Error('document is not available'));
                return;
            }

            var script = doc.createElement('script');
            script.src = src;
            script.async = true;
            script.onload = function () { resolve(); };
            script.onerror = function () { reject(new Error('failed to load ' + src)); };
            (doc.head || doc.documentElement).appendChild(script);
        });
    }

    /**
     * 引导入口。
     * @param {Object} root window
     * @param {Object} doc document
     * @returns {Promise<Object|null>} tracer
     */
    function bootstrap(root, doc) {
        if (!root || !doc) return Promise.resolve(null);

        var script = currentScript(doc);
        var config = readConfig(script, doc);
        if (!config.appId && !config.configUrl) {
            if (config.debug && root.console) root.console.warn('[Stardust] data-app-id or data-config-url is required');
            return Promise.resolve(null);
        }

        var relay = String(config.mode || '').toLowerCase() === 'relay';
        var server = config.server ? String(config.server).replace(/\/+$/, '') : '';
        var staticToken = !!config.token;
        if (!config.configUrl && server && config.appId)
            config.configUrl = server + '/stardust/browser-config?appId=' + encodeURIComponent(config.appId);
        if (!relay && !config.tokenUrl && !staticToken && server && config.appId)
            config.tokenUrl = server + '/stardust/browser-token';
        if (relay && !config.report && !config.reportUrl) config.report = '/stardust/collect';

        var ready = root.Stardust && typeof root.Stardust.createTracer === 'function'
            ? Promise.resolve()
            : loadBrowser(doc, resolveSrc(config));

        var configBase = '';
        return ready.then(function () {
            if (config.configUrl) {
                return fetchConfig(root, config.configUrl).then(function (remote) {
                    var merged = mergeConfig(config, remote);
                    // 中转由页面显式选择时，只采用平台下发的采集策略，不被配置端点的直报连接参数改回直报
                    if (relay) {
                        merged.mode = config.mode;
                        merged.report = config.report;
                        merged.reportUrl = config.reportUrl;
                        merged.configUrl = config.configUrl;
                    }
                    // 页面显式提供短期令牌时优先使用它，不被配置端点返回的令牌地址改回申请新令牌
                    if (staticToken) {
                        merged.token = config.token;
                        merged.expire = config.expire;
                        if (!config.tokenUrl) merged.tokenUrl = undefined;
                    }
                    // 令牌端点跟随配置端点解析：直连跨域时相对路径不能落到页面所在站点
                    configBase = absoluteUrl(root, config.configUrl, root && root.location ? root.location.href : '');
                    merged.tokenUrl = absoluteUrl(root, merged.tokenUrl, configBase);
                    return merged;
                }, function () {
                    // 配置端点不可用时回退到 data-stardust-* 与默认值，不阻塞页面
                    return config;
                });
            }
            return config;
        }).then(function (merged) {
            // 未取到配置端点但显式指定了星尘地址时，相对令牌地址按星尘地址解析
            if (!configBase && merged.server && merged.tokenUrl)
                merged.tokenUrl = absoluteUrl(root, merged.tokenUrl, String(merged.server).replace(/\/+$/, '') + '/');

            return start(root, merged);
        }).catch(function (err) {
            if (config.debug && root.console) root.console.warn('[Stardust] bootstrap failed: ' + (err && err.message ? err.message : err));
            return null;
        });
    }

    return {
        bootstrap: bootstrap,
        readConfig: readConfig,
        resolveSrc: resolveSrc,
        mergeConfig: mergeConfig,
        start: start
    };
});
