extern alias web;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using Stardust.Data.Nodes;
using Xunit;

namespace ServerTest.Web;

/// <summary>StarWeb 图表时间轴紧凑标签测试</summary>
public class ChartTimeAxisTests
{
    private static readonly Assembly WebAssembly = typeof(web::Stardust.Web.Areas.Monitors.Charts.AppMinuteStatChart).Assembly;
    private static readonly Type ChartType = Type.GetType("NewLife.Cube.Charts.ECharts, NewLife.Cube", true)!;
    private static readonly Type YAxisType = Type.GetType("NewLife.Cube.Charts.YAxis, NewLife.Cube", true)!;
    private static readonly Type SeriesType = Type.GetType("NewLife.Cube.Charts.Series, NewLife.Cube", true)!;
    private static readonly Type ExtensionType = WebAssembly.GetType("NewLife.Cube.Charts.StardustChartExtensions", true)!;

    [Fact]
    [DisplayName("时间轴紧凑标签：X轴设置formatter并生成格式化脚本")]
    public void SetCompactTimeAxis_UsesShortLabels()
    {
        // 完整版 NewLife.Cube（含 ECharts）与 API 版程序集同名冲突，编译期不能直接绑定 ECharts，改为反射
        var chartType = Type.GetType("NewLife.Cube.Charts.ECharts, NewLife.Cube", true)!;
        var axisType = Type.GetType("NewLife.Cube.Charts.XAxis, NewLife.Cube", true)!;
        var chart = Activator.CreateInstance(chartType)!;
        var axis = Activator.CreateInstance(axisType)!;
        var axes = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(axisType))!;
        axes.Add(axis);
        chartType.GetProperty("XAxis")!.SetValue(chart, axes);

        var extType = typeof(web::Stardust.Web.Areas.Monitors.Charts.AppMinuteStatChart).Assembly
            .GetType("NewLife.Cube.Charts.StardustChartExtensions", true)!;
        var method = extType.GetMethod("SetCompactTimeAxis", BindingFlags.Public | BindingFlags.Static)!;
        var result = method.Invoke(null, [chart]);

        Assert.Same(axis, result);
        var axisLabel = axisType.GetProperty("AxisLabel")!.GetValue(axis)!;
        var formatter = axisLabel.GetType().GetProperty("formatter")!.GetValue(axisLabel);
        var placeholder = Assert.IsType<String>(formatter);
        Assert.StartsWith("{#sdCompactTimeAxisLabel_", placeholder, StringComparison.Ordinal);
        Assert.EndsWith("}", placeholder, StringComparison.Ordinal);
        var fn = placeholder[2..^1];

        var scripts = Assert.IsAssignableFrom<IEnumerable<String>>(chartType.GetProperty("Scripts")!.GetValue(chart));
        var script = Assert.Single(scripts);
        Assert.Contains("function " + fn + "(value, index)", script);
        Assert.Contains("var self = " + fn + ";", script);
        Assert.Contains("typeof value === 'number'", script);
        Assert.Contains("d.getHours() === 0 && d.getMinutes() === 0", script);
        Assert.Contains("self._lastDay", script);

        // 生成的 option 中保留 formatter 占位，_ECharts 视图会把它替换为函数引用
        var json = Assert.IsType<String>(chartType.GetMethod("Build", Type.EmptyTypes)!.Invoke(chart, null));
        Assert.Contains("\"formatter\":\"" + placeholder + "\"", json, StringComparison.Ordinal);
    }

    [Fact]
    [DisplayName("宽跨度正数轴自动启用对数坐标并生成切换脚本")]
    public void OptimizeValueAxes_EnablesLogForWidePositiveRange()
    {
        var axis = NewValueAxis();
        var chart = NewChart([axis], NewSeries("值", [1d, 10d, 1000d]));

        Invoke("OptimizeValueAxes", chart);

        Assert.Equal("log", YAxisType.GetProperty("Type")!.GetValue(axis));
        Assert.Equal(10d, YAxisType.GetProperty("LogBase")!.GetValue(axis));
        Assert.Equal(true, YAxisType.GetProperty("Scale")!.GetValue(axis));
        var scripts = Assert.IsAssignableFrom<IEnumerable<String>>(ChartType.GetProperty("Scripts")!.GetValue(chart));
        Assert.Contains(scripts, e => e.Contains("function sdLogSwitch_", StringComparison.Ordinal));
        var json = Assert.IsType<String>(ChartType.GetMethod("Build", Type.EmptyTypes)!.Invoke(chart, null));
        Assert.Contains("myLog", json, StringComparison.Ordinal);
        Assert.Contains("{#sdLogSwitch_", json, StringComparison.Ordinal);
    }

    [Fact]
    [DisplayName("含零值或跨度不足的轴保持线性并脱离零基线")]
    public void OptimizeValueAxes_KeepsLinearWhenNotLoggable()
    {
        foreach (var data in new Object[][] { [0d, 1d, 1000d], [1d, 10d, 100d], [-1d, 10d, 1000d] })
        {
            var axis = NewValueAxis();
            var chart = NewChart([axis], NewSeries("值", data));

            Invoke("OptimizeValueAxes", chart);

            Assert.Equal("value", YAxisType.GetProperty("Type")!.GetValue(axis));
            Assert.Equal(true, YAxisType.GetProperty("Scale")!.GetValue(axis));
            var json = Assert.IsType<String>(ChartType.GetMethod("Build", Type.EmptyTypes)!.Invoke(chart, null));
            Assert.DoesNotContain("myLog", json, StringComparison.Ordinal);
        }
    }

    [Fact]
    [DisplayName("百分比系列自动换算并让提示框与纯百分比轴显示 %")]
    public void PercentField_ScalesAndFormats()
    {
        var axis = NewValueAxis();
        var chart = NewChart([axis]);
        var list = new List<NodeData> { new() { CpuRate = 0.425 }, new() { CpuRate = 0.5 } };

        var addLine = ExtensionType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m => m.Name == "AddLineByField" && m.GetParameters().Length == 5)
            .MakeGenericMethod(typeof(NodeData));
        var series = addLine.Invoke(null, [chart, list, "CpuRate", null, true])!;

        var data = Assert.IsType<Object[]>(SeriesType.GetProperty("Data")!.GetValue(series));
        Assert.Equal(42.5d, Convert.ToDouble(data[0]));
        Assert.Equal(50d, Convert.ToDouble(data[1]));

        var items = Assert.IsAssignableFrom<System.Collections.Generic.IDictionary<String, Object>>(SeriesType.GetProperty("Items")!.GetValue(series));
        var tooltip = items["tooltip"]!;
        Assert.Equal("{#sdPercentValue}", tooltip.GetType().GetProperty("valueFormatter")!.GetValue(tooltip));

        Invoke("OptimizeValueAxes", chart);
        var axisLabel = YAxisType.GetProperty("AxisLabel")!.GetValue(axis)!;
        Assert.Equal("{#sdPercentValue}", axisLabel.GetType().GetProperty("formatter")!.GetValue(axisLabel));
        Assert.Equal(0, YAxisType.GetProperty("Min")!.GetValue(axis));
        Assert.Equal(100, YAxisType.GetProperty("Max")!.GetValue(axis));
    }

    private static Object NewValueAxis() => Activator.CreateInstance(YAxisType)!;

    private static Object NewSeries(String name, Object[] data)
    {
        var series = Activator.CreateInstance(SeriesType)!;
        SeriesType.GetProperty("Name")!.SetValue(series, name);
        SeriesType.GetProperty("Data")!.SetValue(series, data);
        return series;
    }

    private static Object NewChart(Object[] yAxes, params Object[] series)
    {
        var chart = Activator.CreateInstance(ChartType)!;
        var axes = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(YAxisType))!;
        foreach (var item in yAxes) axes.Add(item);
        ChartType.GetProperty("YAxis")!.SetValue(chart, axes);

        var seriesList = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(SeriesType))!;
        foreach (var item in series) seriesList.Add(item);
        ChartType.GetProperty("Series")!.SetValue(chart, seriesList);
        return chart;
    }

    private static void Invoke(String method, params Object[] args) =>
        ExtensionType.GetMethod(method, BindingFlags.Public | BindingFlags.Static)!.Invoke(null, args);
}
