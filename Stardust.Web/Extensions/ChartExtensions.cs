using NewLife.Cube.ViewModels;
using NewLife.Data;
using XCode;
using XCode.Configuration;

namespace NewLife.Cube.Charts;

/// <summary>星尘图表字段扩展</summary>
/// <remarks>应用层不能直接访问实体字段句柄，按字段名从实体元数据取字段，使图例与提示随当前界面语言显示。</remarks>
public static class StardustChartExtensions
{
    /// <summary>按字段名添加折线系列</summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="chart">图表</param>
    /// <param name="list">实体列表</param>
    /// <param name="fieldName">字段名</param>
    /// <param name="selector">数据选择器，为空时直接使用字段数据</param>
    /// <param name="smooth">是否平滑曲线</param>
    /// <returns>新建的折线系列</returns>
    public static Series AddLineByField<T>(this ECharts chart, IList<T> list, String fieldName, Func<T, Object> selector = null, Boolean smooth = false) where T : IModel
    {
        var field = GetField<T>(fieldName);
        return field == null ? chart.AddLine(list, fieldName, selector, smooth) : chart.AddLine(list, field, selector, smooth);
    }

    /// <summary>按字段名添加系列数据</summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="chart">图表</param>
    /// <param name="list">实体列表</param>
    /// <param name="fieldName">字段名</param>
    /// <param name="type">图表类型，默认折线图</param>
    /// <param name="selector">数据选择器，为空时直接使用字段数据</param>
    /// <returns>新建的系列</returns>
    public static Series AddByField<T>(this ECharts chart, IList<T> list, String fieldName, SeriesTypes type = SeriesTypes.Line, Func<T, Object> selector = null) where T : IModel
    {
        var field = GetField<T>(fieldName);
        return field == null ? chart.Add(list, fieldName, type.ToString().ToLower(), selector) : chart.Add(list, field, type, selector);
    }

    /// <summary>按字段名添加饼图系列</summary>
    /// <typeparam name="T">实体类型</typeparam>
    /// <param name="chart">图表</param>
    /// <param name="list">实体列表</param>
    /// <param name="fieldName">字段名</param>
    /// <param name="selector">数据选择器，为空时直接使用字段数据</param>
    /// <returns>新建的饼图系列</returns>
    public static Series AddPieByField<T>(this ECharts chart, IList<T> list, String fieldName, Func<T, NameValue> selector = null) where T : IModel
    {
        var field = GetField<T>(fieldName);
        return field == null ? chart.AddPie(list, new DataField { Name = fieldName }, selector) : chart.AddPie(list, field, selector);
    }

    private static FieldItem GetField<T>(String fieldName) where T : IModel => typeof(T).AsFactory().Table?.FindByName(fieldName);
}
