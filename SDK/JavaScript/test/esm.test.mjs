/**
 * ESM 导入测试：把包按 npm 包名安装到临时消费者目录，
 * 验证 import/require 条件、子路径导出与 browser 条件都能解析到真实文件。
 */

import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { cpSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const pkg = JSON.parse(readFileSync(join(root, 'package.json'), 'utf8'));
const temp = mkdtempSync(join(tmpdir(), 'stardust-esm-'));

let passed = 0;
let failed = 0;

function test(name, fn) {
    try {
        fn();
        console.log(`✅ ${name}`);
        passed++;
    } catch (err) {
        console.error(`❌ ${name}`);
        console.error(`   ${err && err.stack ? err.stack : err}`);
        failed++;
    }
}

function runNode(args) {
    return execFileSync(process.execPath, args, { cwd: temp, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });
}

try {
    // 模拟 npm 安装：只复制 package.json 与 src，避免依赖仓库里的其它目录
    const target = join(temp, 'node_modules', '@newlifex', 'stardust');
    mkdirSync(target, { recursive: true });
    cpSync(join(root, 'package.json'), join(target, 'package.json'));
    cpSync(join(root, 'src'), join(target, 'src'), { recursive: true });

    writeFileSync(join(temp, 'check.mjs'), [
        "import { readFileSync } from 'node:fs';",
        "import * as rootSdk from '@newlifex/stardust';",
        "import { init as nodeInit } from '@newlifex/stardust';",
        "import browserDefault, { init as browserInit, bootstrap, captureException, flush, version, StardustBrowserTracer } from '@newlifex/stardust/browser';",
        "import loader, { bootstrap as loaderBootstrap, readConfig } from '@newlifex/stardust/loader';",
        "import createExpressMiddleware from '@newlifex/stardust/middleware/express';",
        "import createKoaMiddleware from '@newlifex/stardust/middleware/koa';",
        "import browserMiddleware from '@newlifex/stardust/middleware/browser';",
        "import legacyExpress from '@newlifex/stardust/src/middleware/express';",
        "import legacyKoa from '@newlifex/stardust/src/middleware/koa';",
        "import legacyBrowser from '@newlifex/stardust/src/middleware/browser';",
        "const pkg = JSON.parse(readFileSync(new URL('./node_modules/@newlifex/stardust/package.json', import.meta.url), 'utf8'));",
        "const checks = {",
        "  nodeInit: typeof nodeInit,",
        "  browserInit: typeof browserInit,",
        "  bootstrap: typeof bootstrap,",
        "  captureException: typeof captureException,",
        "  flush: typeof flush,",
        "  version: version,",
        "  defaultTracer: browserDefault === StardustBrowserTracer,",
        "  loaderBootstrap: typeof loaderBootstrap,",
        "  readConfig: typeof readConfig,",
        "  loaderDefault: typeof loader.default,",
        "  express: typeof createExpressMiddleware,",
        "  koa: typeof createKoaMiddleware,",
        "  browserMiddleware: typeof browserMiddleware.installBrowserInterceptors,",
        "  legacyExpress: typeof legacyExpress,",
        "  legacyKoa: typeof legacyKoa,",
        "  legacyBrowser: typeof legacyBrowser.installBrowserInterceptors,",
        "  span: typeof rootSdk.Span,",
        "  rootBootstrap: typeof rootSdk.bootstrap,",
        "  pkgVersion: pkg.version",
        "};",
        "const dynamic = await import('@newlifex/stardust/browser');",
        "checks.dynamicBootstrap = typeof dynamic.bootstrap;",
        "console.log(JSON.stringify(checks));",
    ].join('\n'), 'utf8');

    writeFileSync(join(temp, 'check-browser.mjs'), [
        "import { init, bootstrap } from '@newlifex/stardust';",
        "console.log(JSON.stringify({ init: typeof init, bootstrap: typeof bootstrap }));",
    ].join('\n'), 'utf8');

    writeFileSync(join(temp, 'check.cjs'), [
        "const sdk = require('@newlifex/stardust');",
        "const browser = require('@newlifex/stardust/browser');",
        "const loader = require('@newlifex/stardust/loader');",
        "const express = require('@newlifex/stardust/middleware/express');",
        "const legacyExpress = require('@newlifex/stardust/src/middleware/express');",
        "console.log(JSON.stringify({",
        "  nodeInit: typeof sdk.init,",
        "  browserInit: typeof browser.init,",
        "  bootstrap: typeof browser.bootstrap,",
        "  loaderBootstrap: typeof loader.bootstrap,",
        "  express: typeof express,",
        "  legacyExpress: typeof legacyExpress",
        "}));",
    ].join('\n'), 'utf8');

    test('ESM 按包名导入 Node / 浏览器 / loader 入口均为函数', () => {
        const out = JSON.parse(runNode(['check.mjs']).trim().split(/\r?\n/).pop());
        assert.equal(out.nodeInit, 'function');
        assert.equal(out.browserInit, 'function');
        assert.equal(out.bootstrap, 'function');
        assert.equal(out.captureException, 'function');
        assert.equal(out.flush, 'function');
        assert.equal(out.loaderBootstrap, 'function');
        assert.equal(out.readConfig, 'function');
        assert.equal(out.express, 'function');
        assert.equal(out.legacyExpress, 'function');
        assert.equal(out.koa, 'function');
        assert.equal(out.browserMiddleware, 'function');
        assert.equal(out.legacyExpress, 'function');
        assert.equal(out.legacyKoa, 'function');
        assert.equal(out.legacyBrowser, 'function');
        assert.equal(out.span, 'function');
        assert.equal(out.rootBootstrap, 'function');
        assert.equal(out.dynamicBootstrap, 'function');
        assert.equal(out.defaultTracer, true);
        assert.equal(out.version, pkg.version, 'ESM 导出的 version 应与 package.json 一致');
    });

    test('browser 条件导入根入口得到浏览器 API', () => {
        const out = JSON.parse(runNode(['--conditions=browser', 'check-browser.mjs']).trim().split(/\r?\n/).pop());
        assert.equal(out.init, 'function');
        assert.equal(out.bootstrap, 'function');
    });

    test('CommonJS require 条件仍然可用', () => {
        const out = JSON.parse(runNode(['check.cjs']).trim().split(/\r?\n/).pop());
        assert.equal(out.nodeInit, 'function');
        assert.equal(out.browserInit, 'function');
        assert.equal(out.bootstrap, 'function');
        assert.equal(out.loaderBootstrap, 'function');
        assert.equal(out.express, 'function');
    });
} finally {
    rmSync(temp, { recursive: true, force: true });
}

console.log('\n' + '='.repeat(50));
console.log(`ESM 导入测试完成: ${passed} 通过, ${failed} 失败`);
console.log('='.repeat(50));

if (failed > 0) process.exit(1);
