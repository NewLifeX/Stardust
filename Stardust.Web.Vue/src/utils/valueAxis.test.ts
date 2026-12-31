import { describe, expect, it } from 'vitest';
import { applyReadableValueAxes, isPercentSeriesName, percentValueFormatter } from './valueAxis';

describe('percentValueFormatter · 百分比提示', () => {
  it('百分数最多保留两位小数并带 %', () => {
    expect(percentValueFormatter(12.345)).toBe('12.35%');
    expect(percentValueFormatter(12)).toBe('12%');
    expect(percentValueFormatter('0.5')).toBe('0.5%');
    expect(percentValueFormatter([1, 23.4])).toBe('23.4%');
    expect(percentValueFormatter({ value: 45.67 })).toBe('45.67%');
  });

  it('空值与无法解析的值安全兜底', () => {
    expect(percentValueFormatter(null)).toBe('-');
    expect(percentValueFormatter(undefined)).toBe('-');
    expect(percentValueFormatter('')).toBe('-');
    expect(percentValueFormatter('abc')).toBe('abc');
  });
});

describe('isPercentSeriesName', () => {
  it('识别半角/全角括号百分号与百分比字样', () => {
    expect(isPercentSeriesName('CPU率(%)')).toBe(true);
    expect(isPercentSeriesName('CPU率（%）')).toBe(true);
    expect(isPercentSeriesName('百分比')).toBe(true);
    expect(isPercentSeriesName('平均耗时(ms)')).toBe(false);
    expect(isPercentSeriesName(undefined)).toBe(false);
  });
});

describe('applyReadableValueAxes · 数值轴可读性', () => {
  it('全为正数且跨度达到 1000 倍：启用 log10 与 scale，并返回可切换轴', () => {
    const option = {
      yAxis: { type: 'value', axisLabel: { color: '#666' } },
      series: [{ name: '耗时', type: 'line', data: [1, 50, 5000] }],
    };
    const r = applyReadableValueAxes(option);
    const axis = r.option.yAxis as Record<string, unknown>;
    expect(axis.type).toBe('log');
    expect(axis.logBase).toBe(10);
    expect(axis.scale).toBe(true);
    expect(axis.axisLabel).toEqual({ color: '#666' });
    expect(r.loggableAxes).toEqual([0]);
    // 不改原对象
    expect((option.yAxis as Record<string, unknown>).type).toBe('value');
  });

  it('跨度不够或含零/负数：只设置 scale，不启用对数', () => {
    for (const data of [[1, 10, 100], [0, 10, 10000], [-1, 10, 10000]]) {
      const option = { yAxis: { type: 'value' }, series: [{ name: '值', data }] };
      const r = applyReadableValueAxes(option);
      const axis = r.option.yAxis as Record<string, unknown>;
      expect(axis.type).toBe('value');
      expect(axis.scale).toBe(true);
      expect(r.loggableAxes).toEqual([]);
    }
  });

  it('百分比系列/百分比轴/显式 min-max 的轴不自动对数', () => {
    const percentSeries = {
      yAxis: { type: 'value' },
      series: [{ name: 'CPU率(%)', data: [0.01, 10000] }],
    };
    const r1 = applyReadableValueAxes(percentSeries);
    expect(r1.option).toBe(percentSeries);
    expect(r1.loggableAxes).toEqual([]);

    const percentAxis = {
      yAxis: { type: 'value', name: '百分比(%)' },
      series: [{ name: 'CPU', data: [0.01, 10000] }],
    };
    expect(applyReadableValueAxes(percentAxis).option).toBe(percentAxis);

    const fixed = {
      yAxis: { type: 'value', min: 0, max: 100 },
      series: [{ name: '值', data: [0.01, 10000] }],
    };
    const r3 = applyReadableValueAxes(fixed);
    expect((r3.option.yAxis as Record<string, unknown>).type).toBe('value');
    expect(r3.loggableAxes).toEqual([]);
  });

  it('多轴只处理符合条件的轴，百分比轴原样保留', () => {
    const option = {
      yAxis: [
        { type: 'value', name: '调用次数' },
        { type: 'value', name: '百分比(%)' },
      ],
      series: [
        { name: '调用次数', yAxisIndex: 0, data: [2, 5000] },
        { name: 'CPU', yAxisIndex: 1, data: [1, 80] },
      ],
    };
    const r = applyReadableValueAxes(option);
    const axes = r.option.yAxis as Array<Record<string, unknown>>;
    expect(axes[0].type).toBe('log');
    expect(axes[0].scale).toBe(true);
    expect(axes[1]).toBe(option.yAxis[1]);
    expect(r.loggableAxes).toEqual([0]);
  });

  it('混有百分比系列的轴不做对数，但仍设置 scale', () => {
    const option = {
      yAxis: { type: 'value' },
      series: [
        { name: 'CPU率(%)', data: [0.01, 100] },
        { name: '内存(M)', data: [1, 10000] },
      ],
    };
    const r = applyReadableValueAxes(option);
    const axis = r.option.yAxis as Record<string, unknown>;
    expect(axis.type).toBe('value');
    expect(axis.scale).toBe(true);
    expect(r.loggableAxes).toEqual([]);
  });

  it('兼容对象数据点与缺失 yAxis/series 的 option', () => {
    const r = applyReadableValueAxes({
      yAxis: { type: 'value' },
      series: [{ name: '值', data: [{ value: 1 }, null, { value: 5000 }] }],
    });
    expect((r.option.yAxis as Record<string, unknown>).type).toBe('log');
    expect(applyReadableValueAxes({ xAxis: {} }).loggableAxes).toEqual([]);
    expect(applyReadableValueAxes({ yAxis: { type: 'value' } }).loggableAxes).toEqual([]);
  });
});
