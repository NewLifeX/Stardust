/**
 * Stardust JavaScript SDK 的 ESM 入口。
 * 复用 CommonJS 实现，不引入构建步骤。
 */
import sdk from './index.js';

export default sdk;

export const StardustTracer = sdk.StardustTracer;
export const StardustBrowserTracer = sdk.StardustBrowserTracer;
export const Span = sdk.Span;
export const SpanBuilder = sdk.SpanBuilder;
export const createTracer = sdk.createTracer;
export const init = sdk.init;
export const installBrowserInterceptors = sdk.installBrowserInterceptors;
export const installFetchInterceptor = sdk.installFetchInterceptor;
export const installXHRInterceptor = sdk.installXHRInterceptor;
export const bootstrap = sdk.bootstrap;
export const installAutoInstrumentation = sdk.installAutoInstrumentation;
export const parseTraceparent = sdk.parseTraceparent;
export const formatTraceparent = sdk.formatTraceparent;
export const generateTraceId = sdk.generateTraceId;
export const generateSpanId = sdk.generateSpanId;
export const getCurrentSpan = sdk.getCurrentSpan;
export const runWithSpan = sdk.runWithSpan;
