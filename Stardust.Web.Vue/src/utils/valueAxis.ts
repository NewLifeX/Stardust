// src/utils/valueAxis.ts
// StarWeb 数值轴可读性：
//  - 数值轴脱离零基线（scale），让小幅波动也能展开
//  - 同一轴全部为正数且跨度达到 1000 倍时自动使用 log10 对数轴，并由 EChart 提供对数/线性切换
//  - 百分比系列/百分比轴保持线性，不做自动对数

const LOG_RANGE_THRESHOLD = 1000;

/** 百分比提示：数值已是百分数（12.5 表示 12.5%），最多保留两位小数 */
export function percentValueFormatter(value: unknown): string {
  if (value === null || value === undefined || value === '') return '-';

  let v: unknown = value;
  if (typeof v === 'object') {
    if (Array.isArray(v)) v = v[v.length - 1];
    else if ('value' in (v as Record<string, unknown>)) v = (v as Record<string, unknown>).value;
  }
  const n = Number(v);
  if (Number.isNaN(n)) return String(v);
  return `${Math.round(n * 100) / 100}%`;
}

/** 系列名是否为百分比指标，例如 "CPU率(%)" / "CPU %" / "百分比" */
export function isPercentSeriesName(name: unknown): boolean {
  return typeof name === 'string' && (name.includes('%') || name.includes('百分比'));
}

function numericSeriesValues(data: unknown): number[] {
  if (!Array.isArray(data)) return [];
  const out: number[] = [];
  for (const item of data) {
    let v: unknown = item;
    if (v !== null && typeof v === 'object') {
      if (Array.isArray(v)) v = v[v.length - 1];
      else if ('value' in (v as Record<string, unknown>)) v = (v as Record<string, unknown>).value;
    }
    if (typeof v === 'number' && Number.isFinite(v)) out.push(v);
  }
  return out;
}

function isPercentAxisName(axis: Record<string, unknown>): boolean {
  if (isPercentSeriesName(axis.name)) return true;
  const label = axis.axisLabel;
  if (label && typeof label === 'object') {
    const formatter = (label as Record<string, unknown>).formatter;
    if (typeof formatter === 'string' && formatter.includes('%')) return true;
  }
  return false;
}

export interface ReadableValueAxesResult {
  /** 处理后的 option（无改动时返回原对象） */
  option: Record<string, unknown>;
  /** 已切换为对数轴、可在线性/对数之间切换的 Y 轴索引 */
  loggableAxes: number[];
}

/** 统一处理数值 Y 轴：scale 脱离零基线，宽跨度正数轴自动切 log10 并返回可切换轴索引 */
export function applyReadableValueAxes(option: Record<string, unknown>): ReadableValueAxesResult {
  const raw = option.yAxis;
  if (raw == null) return { option, loggableAxes: [] };

  const axes = Array.isArray(raw) ? raw : [raw];
  const rawSeries = option.series;
  const seriesList: Record<string, unknown>[] = Array.isArray(rawSeries)
    ? (rawSeries as unknown[]).filter((s): s is Record<string, unknown> => s !== null && typeof s === 'object')
    : rawSeries && typeof rawSeries === 'object'
      ? [rawSeries as Record<string, unknown>]
      : [];

  const byAxis = new Map<number, Record<string, unknown>[]>();
  for (const s of seriesList) {
    const index = typeof s.yAxisIndex === 'number' ? s.yAxisIndex : 0;
    const list = byAxis.get(index) ?? [];
    list.push(s);
    byAxis.set(index, list);
  }

  const loggableAxes: number[] = [];
  let changed = false;
  const nextAxes = axes.map((rawAxis, index) => {
    if (rawAxis === null || typeof rawAxis !== 'object') return rawAxis;
    const axis = rawAxis as Record<string, unknown>;
    if ((axis.type ?? 'value') !== 'value') return rawAxis;

    const list = byAxis.get(index) ?? [];
    if (list.length === 0) return rawAxis;
    const hasPercent = list.some((s) => isPercentSeriesName(s.name));
    // 百分比轴（或纯百分比系列轴）保持 0 基线线性刻度；混有百分比系列的轴只做 scale，不做对数
    if (isPercentAxisName(axis) || list.every((s) => isPercentSeriesName(s.name))) return rawAxis;

    let min = Number.POSITIVE_INFINITY;
    let max = Number.NEGATIVE_INFINITY;
    let count = 0;
    for (const s of list) {
      for (const v of numericSeriesValues(s.data)) {
        if (v < min) min = v;
        if (v > max) max = v;
        count++;
      }
    }
    if (count === 0) return rawAxis;

    let next = axis;
    if (axis.scale !== true) {
      next = { ...next, scale: true };
      changed = true;
    }
    const hasExplicitRange = axis.min != null || axis.max != null;
    if (!hasPercent && !hasExplicitRange && min > 0 && max / min >= LOG_RANGE_THRESHOLD) {
      next = { ...next, type: 'log', logBase: 10 };
      loggableAxes.push(index);
      changed = true;
    }
    return next;
  });
  if (!changed) return { option, loggableAxes };
  return { option: { ...option, yAxis: Array.isArray(raw) ? nextAxes : nextAxes[0] }, loggableAxes };
}
