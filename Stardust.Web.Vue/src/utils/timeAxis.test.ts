import { describe, expect, it } from 'vitest';
import { applyCompactTimeAxis, applyTimeAxis, compactTimeAxisLabel, createCompactTimeAxisFormatter } from './timeAxis';

describe('compactTimeAxisLabel · 时间轴短标签', () => {
  it('同一日内显示 HH:mm，零点与纯日期显示 MM-dd', () => {
    expect(compactTimeAxisLabel('2026-12-30 07:50:00')).toBe('07:50');
    expect(compactTimeAxisLabel('2026-12-31 00:00:00')).toBe('12-31');
    expect(compactTimeAxisLabel('2026-12-31')).toBe('12-31');
    expect(compactTimeAxisLabel('2026/12/30 7:05')).toBe('07:05');
    expect(compactTimeAxisLabel('2026-12-31T00:05:00')).toBe('00:05');
  });

  it('小时粒度（无分钟）补成 HH:00，零点仍显示日期', () => {
    expect(compactTimeAxisLabel('2026-11-08 09')).toBe('09:00');
    expect(compactTimeAxisLabel('2026-11-08 00')).toBe('11-08');
  });

  it('已缩短的标签与非时间文本原样返回', () => {
    expect(compactTimeAxisLabel('09:05')).toBe('09:05');
    expect(compactTimeAxisLabel('bad')).toBe('bad');
    expect(compactTimeAxisLabel('')).toBe('');
    expect(compactTimeAxisLabel(null)).toBe('');
  });

  it('兼容上午/下午与 AM/PM 格式', () => {
    expect(compactTimeAxisLabel('2026/12/30 上午7:50:00')).toBe('07:50');
    expect(compactTimeAxisLabel('2026/12/31 上午12:15:00')).toBe('00:15');
    expect(compactTimeAxisLabel('2026/12/30 下午1:20:00')).toBe('13:20');
    expect(compactTimeAxisLabel('2026/12/30 下午12:00:00')).toBe('12:00');
    expect(compactTimeAxisLabel('2026/12/30 上午12:00:00')).toBe('12-30');
  });

  it('数值按本地时间戳处理', () => {
    expect(compactTimeAxisLabel(new Date(2026, 11, 31, 0, 0, 0).getTime())).toBe('12-31');
    expect(compactTimeAxisLabel(new Date(2026, 11, 30, 7, 50, 0).getTime())).toBe('07:50');
  });
});

describe('createCompactTimeAxisFormatter · 跨天状态', () => {
  it('零点刻度被跳过时，跨天后的首个可见刻度显示日期', () => {
    const fmt = createCompactTimeAxisFormatter();
    const out = ['07:50', '23:35', '00:20', '01:05'].map((hm, i) =>
      fmt(`2026-12-${i < 2 ? '30' : '31'} ${hm}:00`, [0, 189, 198, 207][i]),
    );
    expect(out).toEqual(['07:50', '23:35', '12-31', '01:05']);
  });

  it('零点刻度直接显示日期，次日其余刻度回到 HH:mm', () => {
    const fmt = createCompactTimeAxisFormatter();
    expect([
      fmt('2026-12-30 23:35:00', 189),
      fmt('2026-12-31 00:00:00', 194),
      fmt('2026-12-31 00:45:00', 203),
    ]).toEqual(['23:35', '12-31', '00:45']);
  });

  it('新一轮渲染（index 回落）重置跨天状态', () => {
    const fmt = createCompactTimeAxisFormatter();
    expect(fmt('2026-12-31 01:00:00', 200)).toBe('01:00');
    expect(fmt('2026-12-30 07:50:00', 0)).toBe('07:50');
    expect(fmt('2026-12-30 23:35:00', 189)).toBe('23:35');
    expect(fmt('2026-12-31 00:20:00', 198)).toBe('12-31');
  });

  it('time 轴数值刻度同样识别跨天', () => {
    const fmt = createCompactTimeAxisFormatter();
    expect([
      fmt(new Date(2026, 11, 30, 23, 30).getTime(), 0),
      fmt(new Date(2026, 11, 31, 0, 20).getTime(), 1),
      fmt(new Date(2026, 11, 31, 4, 0).getTime(), 2),
    ]).toEqual(['23:30', '12-31', '04:00']);
  });
});

describe('applyCompactTimeAxis · 给时间 X 轴挂 formatter', () => {
  const palette = { color: '#606266' };

  it('类目轴 data 是完整日期时间：加 formatter，data 与 tooltip 保持完整', () => {
    const option: Record<string, unknown> = {
      tooltip: { trigger: 'axis' },
      xAxis: { type: 'category', data: ['2026-12-30 07:50:00', '2026-12-31 00:00:00'], axisLabel: palette },
    };
    const next = applyCompactTimeAxis(option);
    const axis = next.xAxis as { data: string[]; axisLabel: { color: string; formatter: unknown } };
    expect(axis.data).toEqual(['2026-12-30 07:50:00', '2026-12-31 00:00:00']);
    expect(axis.axisLabel).toMatchObject({ color: '#606266' });
    expect(typeof axis.axisLabel.formatter).toBe('function');
    expect((axis.axisLabel.formatter as (v: string, i: number) => string)('2026-12-30 07:50:00', 0)).toBe('07:50');
    expect(next.tooltip).toBe(option.tooltip);
    // 不改原对象
    expect((option.xAxis as { axisLabel: { formatter?: unknown } }).axisLabel.formatter).toBeUndefined();
  });

  it('time 轴加 formatter 并保留已有 axisLabel 样式', () => {
    const next = applyCompactTimeAxis({ xAxis: { type: 'time', axisLabel: { fontSize: 12 } } });
    const axis = next.xAxis as { axisLabel: { fontSize: number; formatter: unknown } };
    expect(axis.axisLabel.fontSize).toBe(12);
    expect(typeof axis.axisLabel.formatter).toBe('function');
  });

  it('已缩短标签、普通类目名与数字类目不改', () => {
    for (const xAxis of [
      { type: 'category', data: ['09:05', '10:05'] },
      { type: 'category', data: ['GET /api/user', 'POST /api/order'] },
      { type: 'category', data: [1, 2, 3] },
      { type: 'category', data: [] },
    ]) {
      const option = { xAxis };
      expect(applyCompactTimeAxis(option)).toBe(option);
    }
    expect(applyCompactTimeAxis({ yAxis: { type: 'value' } })).toEqual({ yAxis: { type: 'value' } });
  });

  it('已有 formatter 的轴不改（尊重业务配置）', () => {
    const formatter = (v: string): string => v;
    const option = { xAxis: { type: 'time', axisLabel: { formatter } } };
    expect(applyCompactTimeAxis(option)).toBe(option);
  });

  it('xAxis 为数组时只处理适用的轴', () => {
    const next = applyCompactTimeAxis({
      xAxis: [
        { type: 'category', data: ['a', 'b'] },
        { type: 'time' },
      ],
    });
    const axes = next.xAxis as Array<{ axisLabel?: { formatter?: unknown } }>;
    expect(axes[0].axisLabel?.formatter).toBeUndefined();
    expect(typeof axes[1].axisLabel?.formatter).toBe('function');
  });
});

describe('applyTimeAxis · 日期类目轴转 time 时间轴', () => {
  it('完整日期标签转时间轴，系列数据转 [时间戳, 值]，缺失时段按真实时间跨度排布', () => {
    const option: Record<string, unknown> = {
      xAxis: { type: 'category', data: ['2026-12-30 07:50:00', '2026-12-30 08:00:00', '2026-12-31 00:00:00'], boundaryGap: false },
      series: [
        { name: '总次数', type: 'line', data: [10, 12, 30] },
        { name: '错误数', type: 'line', yAxisIndex: 1, data: [0, null, 2] },
      ],
    };
    const next = applyTimeAxis(option);
    const axis = next.xAxis as Record<string, unknown>;
    expect(axis.type).toBe('time');
    expect(axis.data).toBeUndefined();
    expect(axis.boundaryGap).toBe(false);

    const series = next.series as Array<{ data: unknown[] }>;
    const t = (y: number, mo: number, d: number, h: number, mi: number) => new Date(y, mo - 1, d, h, mi, 0).getTime();
    expect(series[0].data).toEqual([
      [t(2026, 12, 30, 7, 50), 10],
      [t(2026, 12, 30, 8, 0), 12],
      [t(2026, 12, 31, 0, 0), 30],
    ]);
    expect(series[1].data).toEqual([
      [t(2026, 12, 30, 7, 50), 0],
      [t(2026, 12, 30, 8, 0), null],
      [t(2026, 12, 31, 0, 0), 2],
    ]);
    // 不改原对象
    expect((option.xAxis as Record<string, unknown>).type).toBe('category');
    expect((option.series as Array<{ data: unknown[] }>)[0].data).toEqual([10, 12, 30]);
  });

  it('纯日期（按天）标签同样转时间轴', () => {
    const next = applyTimeAxis({
      xAxis: { type: 'category', data: ['2026-11-01', '2026-11-03'] },
      series: [{ type: 'line', data: [1, 3] }],
    });
    expect((next.xAxis as Record<string, unknown>).type).toBe('time');
    const data = (next.series as Array<{ data: unknown[] }>)[0].data;
    expect(data[0]).toEqual([new Date(2026, 10, 1).getTime(), 1]);
    expect(data[1]).toEqual([new Date(2026, 10, 3).getTime(), 3]);
  });

  it('非日期类目、数据长度不一致或对象数据点保持原 option', () => {
    const nonDate = { xAxis: { type: 'category', data: ['GET /api', 'POST /api'] }, series: [{ data: [1, 2] }] };
    expect(applyTimeAxis(nonDate)).toBe(nonDate);

    const mismatch = { xAxis: { type: 'category', data: ['2026-11-01', '2026-11-02'] }, series: [{ data: [1] }] };
    expect(applyTimeAxis(mismatch)).toBe(mismatch);

    const objectData = { xAxis: { type: 'category', data: ['2026-11-01', '2026-11-02'] }, series: [{ data: [{ value: 1 }, { value: 2 }] }] };
    expect(applyTimeAxis(objectData)).toBe(objectData);
  });

  it('多 X 轴只转换日期轴及其对应系列', () => {
    const next = applyTimeAxis({
      xAxis: [
        { type: 'category', data: ['2026-11-01', '2026-11-02'] },
        { type: 'category', data: ['A', 'B'] },
      ],
      series: [
        { name: '日期', data: [1, 2] },
        { name: '名称', xAxisIndex: 1, data: [3, 4] },
      ],
    });
    const axes = next.xAxis as Array<Record<string, unknown>>;
    expect(axes[0].type).toBe('time');
    expect(axes[1].type).toBe('category');
    const series = next.series as Array<{ data: unknown[] }>;
    expect(series[0].data[0]).toEqual([new Date(2026, 10, 1).getTime(), 1]);
    expect(series[1].data).toEqual([3, 4]);
  });
});
