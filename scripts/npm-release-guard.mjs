// npm 稳定版发布守卫：本地包版本必须高于 npm latest，避免在旧提交发 latest 把线上版本降级。
// 用法：node scripts/npm-release-guard.mjs <npm-latest> [package.json 相对路径]
// 输出：skip=true|false，供 publish-npm.yml 写入 GITHUB_OUTPUT。
import { readFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const manifest = process.argv[3] || 'SDK/JavaScript/package.json';
const pkg = JSON.parse(readFileSync(resolve(root, manifest), 'utf8'));
const latest = process.argv[2] || '';

function parse(version) {
  const [core, pre = ''] = String(version).split('-', 2);
  return { nums: core.split('.').map(Number), pre };
}

function compare(a, b) {
  const pa = parse(a);
  const pb = parse(b);
  for (let i = 0; i < Math.max(pa.nums.length, pb.nums.length); i++) {
    const x = pa.nums[i] || 0;
    const y = pb.nums[i] || 0;
    if (x !== y) return x - y;
  }
  if (pa.pre === pb.pre) return 0;
  if (!pa.pre) return 1;
  if (!pb.pre) return -1;
  return pa.pre.localeCompare(pb.pre);
}

const skip = !!latest && compare(pkg.version, latest) <= 0;
console.log(`skip=${skip}`);
console.log(`::notice::本地版本 ${pkg.version}，npm latest ${latest || '无'}，${skip ? '跳过发布' : '继续发布'}`);
