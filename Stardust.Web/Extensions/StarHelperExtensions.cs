using NewLife.Cube.ViewModels;

namespace NewLife.Cube.Extensions;

/// <summary>星尘列表字段扩展</summary>
public static class StarHelperExtensions
{
    /// <summary>按当前请求语言输出追踪链接文字。立方 TraceUrl 固定使用中文单元格文字且不参与词表翻译</summary>
    /// <param name="fields">字段集合</param>
    /// <param name="fieldName">追踪标识字段名</param>
    /// <returns>追踪链接字段</returns>
    public static ListField? LocalizedTraceUrl(this NewLife.Cube.FieldCollection fields, String fieldName = "TraceId")
    {
        var df = fields.TraceUrl(fieldName);
        if (df == null) return null;

        // 清空固定中文单元格文字，改为按请求语言计算，保留 Url/Title/可见性
        df.Text = null;
        df.GetValue = _ => L.T("追踪"); // ui

        return df;
    }

    /// <summary>给列表列补计量单位。表头改用「描述(单位)」词条，单位随语言词表走，避免裸数字难读</summary>
    /// <param name="fields">字段集合</param>
    /// <param name="fieldName">字段名</param>
    /// <param name="unit">单位，如 (M)、(ms)、(%)</param>
    public static void SetUnit(this NewLife.Cube.FieldCollection fields, String fieldName, String unit)
    {
        if (fields.GetField(fieldName) is not ListField df) return;

        var name = df.DisplayName + "";
        if (name.IsNullOrEmpty() || name.EndsWith(unit)) return;

        df.DisplayName = name + unit;
        df.Header = name + unit;
    }
}
