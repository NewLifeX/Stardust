// src/utils/timeAxis.ts
// StarWeb 曲线图时间轴紧凑标签：同一日内只显示 HH:mm，零点（含按天统计的日期点）显示 MM-dd。
// 刻度数据仍保留完整时间，提示框、数据视图与导出不受影响。

/** 完整日期前缀：YYYY-MM-DD / YYYY/MM/DD，可带小时（及可选分钟、可选上午/下午） */
const DATE_TIME_RE = /^(\d{4})[-\/](\d{1,2})[-\/](\d{1,2})(?:[ T]+(上午|下午|AM|PM)?\s*(\d{1,2})(?::(\d{2}))?)?/i;

const pad = (n: number): string => String(n).padStart(2, '0');

/** 解析时间轴刻度值：数值/Date/日期字符串；无法识别返回 null */
function parseTimeValue(value: unknown): Date | null {
  if (value == null) return null;

  let d: Date | null = null;
  if (value instanceof Date) {
    d = value;
  } else if (typeof value === 'number') {
    d = new Date(value);
  } else {
    const s = String(value);
    const m = DATE_TIME_RE.exec(s);
    if (m) {
      let h = +(m[5] ?? 0);
      if (m[4]) {
        const pm = /^(下午|PM)$/i.test(m[4]);
        if (h === 12) h = 0;
        if (pm) h += 12;
      }
      d = new Date(+m[1], +m[2] - 1, +m[3], h, +(m[6] ?? 0));
    } else if (/[-\/]/.test(s)) {
      const t = new Date(s);
      if (!Number.isNaN(t.getTime())) d = t;
    }
  }
  return d && !Number.isNaN(d.getTime()) ? d : null;
}

/** 同一日内 HH:mm，零点 MM-dd */
function shortLabel(d: Date): string {
  return d.getHours() === 0 && d.getMinutes() === 0
    ? `${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
    : `${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

/**
 * 时间轴刻度短标签。
 * - 带完整日期的时间：零点显示 MM-dd，其余显示 HH:mm
 * - 已有的短标签（如 09:05）或无法识别的值：原样返回
 * - 数值按 ECharts time 轴的时间戳处理（本地时区）
 */
export function compactTimeAxisLabel(value: unknown): string {
  if (value == null) return '';
  const d = parseTimeValue(value);
  return d ? shortLabel(d) : String(value);
}

/**
 * 创建带跨天状态的 formatter。
 * ECharts 会按宽度跳过部分刻度，零点刻度可能不显示，因此跨天后的首个可见刻度也显示 MM-dd。
 */
export function createCompactTimeAxisFormatter(): (value: unknown, index?: number) => string {
  let lastIndex = -1;
  let lastDay = '';

  return (value, index) => {
    if (value == null) return '';
    const d = parseTimeValue(value);
    if (!d) return String(value);

    // 每次渲染从最小刻度重新开始，避免沿用上一轮渲染的跨天状态
    if (typeof index !== 'number' || !Number.isFinite(index) || index <= lastIndex) lastDay = '';
    if (typeof index === 'number' && Number.isFinite(index)) lastIndex = index;
    const day = `${d.getFullYear()}-${d.getMonth() + 1}-${d.getDate()}`;
    const changed = lastDay !== '' && lastDay !== day;
    lastDay = day;

    return changed ? `${pad(d.getMonth() + 1)}-${pad(d.getDate())}` : shortLabel(d);
  };
}

/** 类目标签是否都是带完整日期的字符串 */
function hasFullDate(value: unknown): boolean {
  return typeof value === 'string' && DATE_TIME_RE.test(value);
}

function fullDateTimestamp(value: unknown): number | null {
  if (!hasFullDate(value)) return null;
  const d = parseTimeValue(value);
  return d ? d.getTime() : null;
}

function isConvertibleSeriesValue(value: unknown): boolean {
  if (value == null) return true;
  return typeof value === 'number' || typeof value === 'string' || typeof value === 'boolean';
}

/**
 * 把带完整日期标签的类目 X 轴转换为真正的 time 时间轴，并把系列数据改为 [时间戳, 值]。
 * 时间轴按真实时间比例排布，缺失时段不会被压缩；不满足转换条件时保持原 option。
 */
export function applyTimeAxis(option: Record<string, unknown>): Record<string, unknown> {
  const rawAxis = option.xAxis;
  if (rawAxis == null) return option;

  const axes = Array.isArray(rawAxis) ? rawAxis : [rawAxis];
  const rawSeries = option.series;
  const rawSeriesList = Array.isArray(rawSeries)
    ? rawSeries
    : rawSeries && typeof rawSeries === 'object'
      ? [rawSeries]
      : [];
  const nextSeries = rawSeriesList.map((s) => (s && typeof s === 'object' ? { ...(s as Record<string, unknown>) } : s));

  let changed = false;
  const nextAxes = axes.map((raw, axisIndex) => {
    if (raw === null || typeof raw !== 'object') return raw;
    const axis = raw as Record<string, unknown>;
    if (axis.type !== undefined && axis.type !== 'category') return raw;
    const data = axis.data;
    if (!Array.isArray(data) || data.length === 0) return raw;

    const times = data.map(fullDateTimestamp);
    if (times.some((t) => t === null)) return raw;

    // 找到使用该 X 轴的系列；任何系列结构不符合预期时整轴不转换，避免破坏图表
    const matched: number[] = [];
    for (let i = 0; i < nextSeries.length; i++) {
      const s = nextSeries[i];
      if (!s || typeof s !== 'object') continue;
      const series = s as Record<string, unknown>;
      const xIndex = typeof series.xAxisIndex === 'number' ? series.xAxisIndex : 0;
      if (xIndex !== axisIndex) continue;
      const seriesData = series.data;
      if (!Array.isArray(seriesData) || seriesData.length !== data.length || !seriesData.every(isConvertibleSeriesValue)) return raw;
      matched.push(i);
    }
    if (matched.length === 0) return raw;

    for (const i of matched) {
      const series = nextSeries[i] as Record<string, unknown>;
      const seriesData = series.data as unknown[];
      series.data = seriesData.map((value, index) => [times[index], value]);
    }
    changed = true;
    const nextAxis: Record<string, unknown> = { ...axis, type: 'time' };
    delete nextAxis.data;
    return nextAxis;
  });
  if (!changed) return option;

  const result: Record<string, unknown> = { ...option, xAxis: Array.isArray(rawAxis) ? nextAxes : nextAxes[0] };
  if (rawSeries !== undefined) result.series = Array.isArray(rawSeries) ? nextSeries : nextSeries[0];
  return result;
}

/**
 * 为 ECharts option 的时间 X 轴挂上紧凑标签 formatter。
 * 适用于 type=time，以及 data 全部是完整日期时间字符串的类目轴；已有 formatter 的轴不改。
 * 返回新对象，不修改传入的 option。
 */
export function applyCompactTimeAxis(option: Record<string, unknown>): Record<string, unknown> {
  const raw = option.xAxis;
  if (raw == null) return option;

  const axes = Array.isArray(raw) ? raw : [raw];
  let changed = false;
  const next = axes.map((item) => {
    if (item === null || typeof item !== 'object') return item;
    const axis = item as Record<string, unknown>;
    const isTime = axis.type === 'time';
    const data = axis.data;
    const isTimeCategory =
      (axis.type === 'category' || axis.type === undefined) &&
      Array.isArray(data) &&
      data.length > 0 &&
      data.every(hasFullDate);
    if (!isTime && !isTimeCategory) return item;

    const axisLabel = axis.axisLabel && typeof axis.axisLabel === 'object'
      ? (axis.axisLabel as Record<string, unknown>)
      : {};
    // 业务已显式配置 formatter 时尊重原配置
    if (axisLabel.formatter !== undefined) return item;

    changed = true;
    return { ...axis, axisLabel: { ...axisLabel, formatter: createCompactTimeAxisFormatter() } };
  });
  if (!changed) return option;
  return { ...option, xAxis: Array.isArray(raw) ? next : next[0] };
}
