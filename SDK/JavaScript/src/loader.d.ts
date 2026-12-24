/**
 * Stardust Browser Loader 类型声明。
 *
 * 通常通过 <script data-* defer> 使用，不需要手动调用。
 */

export interface LoaderConfig {
    appId?: string;
    appName?: string;
    server?: string;
    mode?: string;
    report?: string;
    reportUrl?: string;
    credentials?: string;
    configUrl?: string;
    token?: string;
    tokenUrl?: string;
    expire?: string;
    version?: string;
    /** 配置端点的版本字段，start 会作为 version 使用 */
    release?: string;
    environment?: string;
    period?: string | number;
    maxSamples?: string | number;
    maxErrors?: string | number;
    maxTagLength?: string | number;
    requestTagLength?: string | number;
    maxBodySize?: string | number;
    excludes?: string | string[];
    ignore?: string;
    ignoreUrls?: string | string[];
    disabled?: string | string[];
    vitals?: boolean | null;
    enableWebVitals?: boolean;
    tracePropagationTargets?: string | string[];
    debug?: boolean;
    autoInstrument?: boolean;
    traceparent?: string;
    src?: string;
    scriptSrc?: string;
}

export interface StardustLoader {
    /** 读取当前 script 标签上的配置。 */
    readConfig(script: HTMLScriptElement | null, doc: Document): LoaderConfig;
    /** 计算 browser.js 地址。 */
    resolveSrc(config: LoaderConfig): string;
    /** 合并后端配置。 */
    mergeConfig(config: LoaderConfig, remote: Record<string, unknown>): LoaderConfig;
    /** 创建并启动追踪器。 */
    start(root: Window, config: LoaderConfig): unknown;
    /** 引导入口。 */
    bootstrap(root: Window, doc: Document): Promise<unknown>;
}

declare const loader: StardustLoader;
export default loader;
