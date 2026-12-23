/**
 * Stardust Browser SDK 的 ESM 入口。
 * 复用 UMD/CommonJS 实现，不引入构建步骤。
 */
import browser from './browser.js';

export default browser;

export const StardustTracer = browser.StardustTracer;
export const StardustBrowserTracer = browser.StardustBrowserTracer || browser.StardustTracer;
export const createTracer = browser.createTracer;
export const init = browser.init;
export const bootstrap = browser.bootstrap;
export const captureException = browser.captureException;
export const flush = browser.flush;
export const version = browser.version;
export const installBrowserInterceptors = browser.installBrowserInterceptors;
export const installFetchInterceptor = browser.installFetchInterceptor;
export const installXHRInterceptor = browser.installXHRInterceptor;
export const parseTraceparent = browser.parseTraceparent;
export const formatTraceparent = browser.formatTraceparent;
export const generateTraceId = browser.generateTraceId;
export const generateSpanId = browser.generateSpanId;
