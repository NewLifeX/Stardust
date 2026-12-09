namespace StarAgent
{
    /// <summary>本地化翻译快捷入口</summary>
    /// <remarks>
    /// 本工程把 StarAgent 与 Stardust 的源码内联编译进来，而 NewLife.Core 的 L 由源生成器按程序集名生成：
    /// 工具程序集名是小写 staragent，且没有 Locales 词表，生成器不会产出这些源码可解析的 L，
    /// 因此在源码所在的命名空间各补一个入口，转调 Core 的公共本地化 API。
    /// </remarks>
    internal static class L
    {
        /// <summary>翻译指定文本</summary>
        public static String T(String template) => global::NewLife.Localization.Translate(template);

        /// <summary>翻译并格式化指定文本</summary>
        public static String T(String template, params Object[] args) => global::NewLife.Localization.Translate(template, args);

        /// <summary>按日志语言翻译指定文本</summary>
        public static String TLog(String template) => global::NewLife.Localization.TranslateForLog(template);

        /// <summary>按日志语言翻译并格式化指定文本</summary>
        public static String TLog(String template, params Object[] args) => global::NewLife.Localization.TranslateForLog(template, args);
    }
}

namespace Stardust
{
    /// <summary>本地化翻译快捷入口（供内联编译的 Stardust.Managers 源码使用）</summary>
    internal static class L
    {
        /// <summary>翻译指定文本</summary>
        public static String T(String template) => global::NewLife.Localization.Translate(template);

        /// <summary>翻译并格式化指定文本</summary>
        public static String T(String template, params Object[] args) => global::NewLife.Localization.Translate(template, args);

        /// <summary>按日志语言翻译指定文本</summary>
        public static String TLog(String template) => global::NewLife.Localization.TranslateForLog(template);

        /// <summary>按日志语言翻译并格式化指定文本</summary>
        public static String TLog(String template, params Object[] args) => global::NewLife.Localization.TranslateForLog(template, args);
    }
}
