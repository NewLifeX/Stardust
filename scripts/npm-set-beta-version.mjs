// 发布脚本：为 SDK/JavaScript 设置 -beta.<UTC 时间戳> 预发布版本，并同步源码 VERSION 常量。
// 用法：node scripts/npm-set-beta-version.mjs [YYYYMMDDHHMMSS]
// 说明：CI 只在 master 分支发布 beta 时调用，修改仅存在于本次工作流工作区，不回写仓库。
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const sdk = join(root, 'SDK', 'JavaScript');

function timestamp() {
  const d = new Date();
  return [
    d.getUTCFullYear(),
    String(d.getUTCMonth() + 1).padStart(2, '0'),
    String(d.getUTCDate()).padStart(2, '0'),
    String(d.getUTCHours()).padStart(2, '0'),
    String(d.getUTCMinutes()).padStart(2, '0'),
    String(d.getUTCSeconds()).padStart(2, '0'),
  ].join('');
}

const ts = process.argv[2] || timestamp();
if (!/^\d{14}$/.test(ts)) {
  console.error(`时间戳格式应为 YYYYMMDDHHMMSS，实际为 ${ts}`);
  process.exit(1);
}

const pkgFile = join(sdk, 'package.json');
const pkg = JSON.parse(readFileSync(pkgFile, 'utf8'));
if (!pkg.name || !pkg.version) {
  console.error('SDK/JavaScript/package.json 缺少 name 或 version');
  process.exit(1);
}

const base = String(pkg.version).split('-')[0];
const beta = `${base}-beta.${ts}`;

// 包版本与源码默认版本保持一致，避免发布后的 beta 包仍上报正式版本号
const targets = [
  ['src/browser.js', /var VERSION = '[^']+';/, `var VERSION = '${beta}';`],
  ['src/tracer.js', /const DEFAULT_VERSION = '[^']+';/, `const DEFAULT_VERSION = '${beta}';`],
  ['src/app-info.js', /this\.version = opts\.version \? String\(opts\.version\) : '[^']+';/, `this.version = opts.version ? String(opts.version) : '${beta}';`],
];

const edits = targets.map(([relative, pattern, replacement]) => {
  const file = join(sdk, relative);
  const text = readFileSync(file, 'utf8');
  if (!pattern.test(text)) throw new Error(`未在 ${relative} 找到版本常量`);
  return { file, text: text.replace(pattern, replacement) };
});

pkg.version = beta;
writeFileSync(pkgFile, JSON.stringify(pkg, null, 2) + '\n', 'utf8');
for (const edit of edits) writeFileSync(edit.file, edit.text, 'utf8');

console.log(`${pkg.name}@${beta}`);
