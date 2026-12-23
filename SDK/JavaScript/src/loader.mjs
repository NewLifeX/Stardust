/**
 * Stardust Browser Loader 的 ESM 入口。
 * 复用 UMD/CommonJS 实现；导入时不会自动执行 bootstrap。
 */
import loader from './loader.js';

export default loader;

export const bootstrap = loader.bootstrap;
export const readConfig = loader.readConfig;
export const resolveSrc = loader.resolveSrc;
export const mergeConfig = loader.mergeConfig;
export const start = loader.start;
