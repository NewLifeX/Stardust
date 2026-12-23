// 打包检查：运行 npm pack --dry-run --json，确认发布包包含全部入口且不夹带测试/示例。
// 用法：node scripts/npm-pack-check.mjs
import { execSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const sdk = join(root, 'SDK', 'JavaScript');

let stdout = '';
try {
  stdout = execSync('npm pack --dry-run --json', {
    cwd: sdk,
    encoding: 'utf8',
    stdio: ['ignore', 'pipe', 'pipe'],
  });
} catch (err) {
  console.error('npm pack --dry-run 执行失败');
  console.error(err && err.stderr ? String(err.stderr) : String(err));
  process.exit(1);
}

let data;
try {
  data = JSON.parse(stdout);
} catch {
  console.error('无法解析 npm pack --json 输出：');
  console.error(stdout);
  process.exit(1);
}

const entries = Array.isArray(data) ? data : Object.values(data || {});
const entry = entries[0];
if (!entry || !Array.isArray(entry.files)) {
  console.error('npm pack --json 输出缺少 files 列表');
  process.exit(1);
}

const files = new Set(entry.files.map((item) => String(item.path).replace(/\\/g, '/')));
const required = [
  'README.md',
  'package.json',
  'src/index.js',
  'src/index.mjs',
  'src/index.d.ts',
  'src/browser.js',
  'src/browser.mjs',
  'src/browser.d.ts',
  'src/loader.js',
  'src/loader.mjs',
  'src/loader.d.ts',
  'src/tracer.js',
  'src/middleware/express.js',
  'src/middleware/koa.js',
  'src/middleware/browser.js',
];
const missing = required.filter((path) => !files.has(path));
const forbidden = [...files].filter((path) =>
  path.startsWith('test/') ||
  path.startsWith('examples/') ||
  path.startsWith('node_modules/') ||
  path.endsWith('.log'));

const pkg = JSON.parse(readFileSync(join(sdk, 'package.json'), 'utf8'));
const browserSource = readFileSync(join(sdk, 'src', 'browser.js'), 'utf8');
const tracerSource = readFileSync(join(sdk, 'src', 'tracer.js'), 'utf8');
const appInfoSource = readFileSync(join(sdk, 'src', 'app-info.js'), 'utf8');
const browserVersion = (/var VERSION = '([^']+)';/.exec(browserSource) || [])[1];
const tracerVersion = (/const DEFAULT_VERSION = '([^']+)';/.exec(tracerSource) || [])[1];
const appInfoVersion = (/this\.version = opts\.version \? String\(opts\.version\) : '([^']+)';/.exec(appInfoSource) || [])[1];

const errors = [];
if (missing.length > 0) errors.push(`缺少必需文件：${missing.join(', ')}`);
if (forbidden.length > 0) errors.push(`包含不应发布的文件：${forbidden.join(', ')}`);
if (browserVersion !== pkg.version) errors.push(`browser.js VERSION=${browserVersion} 与 package.json ${pkg.version} 不一致`);
if (tracerVersion !== pkg.version) errors.push(`tracer.js DEFAULT_VERSION=${tracerVersion} 与 package.json ${pkg.version} 不一致`);
if (appInfoVersion !== pkg.version) errors.push(`app-info.js 默认版本=${appInfoVersion} 与 package.json ${pkg.version} 不一致`);

if (errors.length > 0) {
  for (const error of errors) console.error(`❌ ${error}`);
  process.exit(1);
}

console.log(`✅ npm pack 检查通过：${entry.files.length} 个文件，版本 ${pkg.version}，未包含 test/examples/node_modules`);
console.log(`   入口文件：${required.filter((path) => path.startsWith('src/')).length} 个均在包内`);
