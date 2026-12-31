using System.Runtime.CompilerServices;
using NewLife;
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
        if (field == null) return chart.AddLine(list, fieldName, selector, smooth);

        if (selector == null && TryGetPercentDivisor(field, out var divisor))
        {
            var series = chart.AddLine(list, field, e => Math.Round(e[field.Name].ToDouble() * 100d / divisor, 2), smooth);
            return chart.SetPercentTooltip(series);
        }
        return chart.AddLine(list, field, selector, smooth);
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
        if (field == null) return chart.Add(list, fieldName, type.ToString().ToLower(), selector);

        if (selector == null && TryGetPercentDivisor(field, out var divisor))
        {
            var series = chart.Add(list, field, type, e => Math.Round(e[field.Name].ToDouble() * 100d / divisor, 2));
            return chart.SetPercentTooltip(series);
        }
        return chart.Add(list, field, type, selector);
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

    /// <summary>设置时间轴紧凑标签。同一日内显示 HH:mm，跨天后的首个可见刻度显示 MM-dd</summary>
    /// <param name="chart">图表</param>
    /// <returns>X轴</returns>
    /// <remarks>兼容 time 轴的数值时间戳，以及以日期时间字符串作为类目的类目轴；提示框仍使用完整时间。类目轴会按可用宽度隐藏部分刻度，零点刻度可能不显示，因此跨天后的首个可见刻度也显示日期。</remarks>
    public static XAxis SetCompactTimeAxis(this ECharts chart)
    {
        var axis = chart?.XAxis?.FirstOrDefault();
        if (axis == null) return null;

        // 同一页面可能有多张图表，函数名带上图表名以隔离跨天状态
        var key = new String((chart.Name + "").Select(ch => Char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
        var fn = $"sdCompactTimeAxisLabel_{key}";
        axis.AxisLabel = new { formatter = $"{{#{fn}}}" };
        if (chart.Scripts.All(e => !e.Contains(fn)))
        {
            chart.Scripts.Add("""
                function __FN__(value, index) {
                    var self = __FN__;
                    var pad = function (n) { return n < 10 ? '0' + n : '' + n; };
                    var d = null;
                    if (typeof value === 'number') {
                        d = new Date(value);
                    } else if (value != null) {
                        var s = String(value);
                        var m = /^(\d{4})[-\/](\d{1,2})[-\/](\d{1,2})(?:[ T]+(上午|下午|AM|PM)?\s*(\d{1,2})(?::(\d{2}))?)?/i.exec(s);
                        if (m) {
                            var h = +(m[5] || 0);
                            if (m[4]) {
                                var pm = /^(下午|PM)$/i.test(m[4]);
                                if (h === 12) h = 0;
                                if (pm) h += 12;
                            }
                            d = new Date(+m[1], +m[2] - 1, +m[3], h, +(m[6] || 0));
                        } else if (/[-\/]/.test(s)) {
                            var t = new Date(s);
                            if (!isNaN(t.getTime())) d = t;
                        }
                    }
                    if (!d || isNaN(d.getTime())) return value == null ? '' : String(value);

                    // 每次渲染从最小刻度重新开始，避免沿用上一轮渲染的跨天状态
                    if (typeof index !== 'number' || !isFinite(index) || index <= self._lastIndex) self._lastDay = null;
                    if (typeof index === 'number' && isFinite(index)) self._lastIndex = index;
                    var day = d.getFullYear() + '-' + (d.getMonth() + 1) + '-' + d.getDate();
                    var changed = self._lastDay != null && self._lastDay !== day;
                    self._lastDay = day;

                    return (d.getHours() === 0 && d.getMinutes() === 0) || changed
                        ? pad(d.getMonth() + 1) + '-' + pad(d.getDate())
                        : pad(d.getHours()) + ':' + pad(d.getMinutes());
                }
                """.Replace("__FN__", fn));
        }
        return axis;
    }

    private sealed class ChartPolishState
    {
        public HashSet<Series> PercentSeries { get; } = [];
        public Boolean Optimized { get; set; }
    }

    private static readonly ConditionalWeakTable<ECharts, ChartPolishState> _states = new();
    private const String PercentFormatterName = "sdPercentValue";
    private const Double LogRangeThreshold = 1000d;
    private const String LogIcon = "path://M3,19 C7,19 7,11 10,8 C13,5 16,5 21,3 L21,21 L3,21 Z";

    private static ChartPolishState GetState(ECharts chart) => _states.GetValue(chart, static _ => new ChartPolishState());

    /// <summary>按魔方 itemtype=percent 规则获取百分比除数</summary>
    /// <param name="field">字段元数据</param>
    /// <param name="divisor">原始值除数。原始值除以该除数后才是占比</param>
    /// <returns>是否百分比字段</returns>
    private static Boolean TryGetPercentDivisor(FieldItem field, out Int32 divisor)
    {
        divisor = 1;
        if (field == null) return false;

        var itemType = field.Column?.ItemType ?? field.Field?.ItemType;
        if (!itemType.EqualIgnoreCase("percent", "Percentage")) return false;

        // 与魔方表格保持一致：描述中的百分之一/千分之一/万分之一表示数据已按该倍数放大
        var description = field.Description ?? field.Column?.Description ?? field.Field?.Description;
        if (!description.IsNullOrEmpty())
        {
            if (description.Contains("万分之一") || description.Contains("1/10000")) divisor = 10000;
            else if (description.Contains("千分之一") || description.Contains("1/1000")) divisor = 1000;
            else if (description.Contains("百分之一") || description.Contains("1/100")) divisor = 100;
            else if (description.Contains("十分之一") || description.Contains("1/10")) divisor = 10;
        }
        return true;
    }

    private static String EnsurePercentFormatter(ECharts chart)
    {
        if (chart.Scripts.All(e => !e.Contains(PercentFormatterName)))
        {
            chart.Scripts.Add("""
                function sdPercentValue(value) {
                    if (value == null || value === '') return '-';
                    if (typeof value === 'object') {
                        if (value.length != null) value = value[value.length - 1];
                        else if (value.value != null) value = value.value;
                    }
                    var n = Number(value);
                    if (isNaN(n)) return String(value);
                    return (Math.round(n * 100) / 100) + '%';
                }
                """);
        }
        return PercentFormatterName;
    }

    /// <summary>让系列提示框将数值显示为百分比</summary>
    /// <param name="chart">图表</param>
    /// <param name="series">系列。数值应已换算为百分数，如 12.5 表示 12.5%</param>
    /// <returns>系列</returns>
    public static Series SetPercentTooltip(this ECharts chart, Series series)
    {
        if (chart == null) throw new ArgumentNullException(nameof(chart));
        if (series == null) throw new ArgumentNullException(nameof(series));

        var fn = EnsurePercentFormatter(chart);
        series["tooltip"] = new { valueFormatter = $"{{#{fn}}}" };
        GetState(chart).PercentSeries.Add(series);
        return series;
    }

    /// <summary>优化数值轴可读性。非百分比轴脱离零基线，量级跨度极大时启用对数坐标并提供切换按钮</summary>
    /// <param name="chart">图表。请在全部系列添加完成后调用</param>
    /// <remarks>百分比轴保持 0~100 线性刻度；含零值、负数或混有百分比系列的轴不自动使用对数坐标。</remarks>
    public static void OptimizeValueAxes(this ECharts chart)
    {
        if (chart == null || chart.YAxis == null || chart.YAxis.Count == 0 || chart.Series == null || chart.Series.Count == 0) return;

        var state = GetState(chart);
        if (state.Optimized) return;
        state.Optimized = true;

        var axisSeries = new Dictionary<Int32, List<Series>>();
        foreach (var series in chart.Series)
        {
            if (series == null) continue;
            var index = (Int32)(series.YAxisIndex ?? 0);
            if (!axisSeries.TryGetValue(index, out var list)) axisSeries[index] = list = [];
            list.Add(series);
        }

        var logAxes = new List<Int32>();
        for (var i = 0; i < chart.YAxis.Count; i++)
        {
            var axis = chart.YAxis[i];
            if (axis == null || !axis.Type.EqualIgnoreCase("value")) continue;
            if (!axisSeries.TryGetValue(i, out var list) || list.Count == 0) continue;

            var percentCount = list.Count(state.PercentSeries.Contains);
            if (percentCount == list.Count && percentCount > 0)
            {
                var fn = EnsurePercentFormatter(chart);
                axis.AxisLabel = new { formatter = $"{{#{fn}}}" };
                axis.Min = 0;
                if (TryGetValueRange(list, out var pMin, out var pMax) && pMin >= 0 && pMax <= 100d) axis.Max = 100;
                axis.Scale = false;
                continue;
            }

            axis.Scale = true;
            // 含百分比系列的混合轴不做对数，避免百分比被压到轴底
            if (percentCount > 0) continue;

            if (TryGetValueRange(list, out var min, out var max) && min > 0 && max / min >= LogRangeThreshold)
            {
                axis.Type = "log";
                axis.LogBase = 10;
                logAxes.Add(i);
            }
        }

        if (logAxes.Count > 0) AddLogSwitch(chart, logAxes);
    }

    private static Boolean TryGetValueRange(IList<Series> list, out Double min, out Double max)
    {
        min = Double.MaxValue;
        max = Double.MinValue;
        var count = 0;
        foreach (var series in list)
        {
            var data = series?.Data;
            if (data == null) continue;
            foreach (var item in data)
            {
                var value = GetNumericValue(item);
                if (value == null) continue;
                var v = value.Value;
                if (Double.IsNaN(v) || Double.IsInfinity(v)) continue;
                if (v < min) min = v;
                if (v > max) max = v;
                count++;
            }
        }
        if (count == 0)
        {
            min = 0;
            max = 0;
            return false;
        }
        return true;
    }

    private static Double? GetNumericValue(Object item)
    {
        if (item == null) return null;
        if (item is Object[] arr)
        {
            for (var i = arr.Length - 1; i >= 0; i--)
            {
                var v = GetNumericValue(arr[i]);
                if (v != null) return v;
            }
            return null;
        }
        if (item is System.Collections.IList list && item is not String)
        {
            for (var i = list.Count - 1; i >= 0; i--)
            {
                var v = GetNumericValue(list[i]);
                if (v != null) return v;
            }
            return null;
        }
        if (item is IConvertible && item is not String && item is not DateTime)
        {
            try
            {
                return Convert.ToDouble(item);
            }
            catch
            {
                return null;
            }
        }
        return null;
    }

    private static void AddLogSwitch(ECharts chart, IList<Int32> axes)
    {
        var key = new String((chart.Name + "").Select(ch => Char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
        var fn = $"sdLogSwitch_{key}";
        var chartName = $"chart_{chart.Name}";
        var ids = String.Join(", ", axes);
        chart.Scripts.Add("""
            function __FN__() {
                var chart = __CHART__;
                var opt = chart.getOption();
                var axisOptions = [];
                var ids = [__IDS__];
                for (var i = 0; i < opt.yAxis.length; i++) {
                    var item = {};
                    if (ids.indexOf(i) >= 0) item.type = opt.yAxis[i].type === 'log' ? 'value' : 'log';
                    axisOptions.push(item);
                }
                chart.setOption({ yAxis: axisOptions });
            }
            """.Replace("__FN__", fn).Replace("__CHART__", chartName).Replace("__IDS__", ids));

        chart["toolbox"] = new
        {
            show = true,
            right = 8,
            top = 0,
            feature = new
            {
                myLog = new
                {
                    show = true,
                    title = "切换对数/线性坐标",
                    icon = LogIcon,
                    onclick = $"{{#{fn}}}"
                }
            }
        };
    }

    private static FieldItem GetField<T>(String fieldName) where T : IModel => typeof(T).AsFactory().Table?.FindByName(fieldName);
}
