import React from 'react';
import { Text, View } from 'react-native';
import Svg, { Circle, Defs, Line, LinearGradient, Path, Rect, Stop } from 'react-native-svg';
import { PAIN_TYPE_LABELS } from '@/lib/options';
import { colors, spacing, typography, type RiskLevel } from '@/lib/theme';
import type { HourlyRiskPoint, PainReading } from '@/lib/types';

/** Distinct colors for overlaying multiple pain-type lines on one chart. */
export const PAIN_SERIES_COLORS = [
  '#5ED3C8',
  '#F2B544',
  '#E8836B',
  '#9B8CFF',
  '#6FB1FF',
  '#7FC8A9',
  '#E876B0',
  '#C0A0FF',
  '#F0A0A0',
  '#88D0E0',
];

export function painColor(type: string, allTypes: string[]): string {
  const idx = allTypes.indexOf(type);
  return PAIN_SERIES_COLORS[(idx < 0 ? 0 : idx) % PAIN_SERIES_COLORS.length];
}

function levelColor(level: RiskLevel) {
  return colors.risk[level];
}

/** Hourly risk as a compact bar strip; each bar is one hour, tinted by level. */
export function HourlyRiskBars({
  points,
  height = 72,
  showLabels = true,
}: {
  points: HourlyRiskPoint[];
  height?: number;
  showLabels?: boolean;
}) {
  if (points.length === 0) return null;
  const barGap = 3;
  const width = 100; // percentage-based via viewBox

  return (
    <View>
      <Svg width="100%" height={height} viewBox={`0 0 ${width} ${height}`} preserveAspectRatio="none">
        {points.map((p, i) => {
          const barWidth = (width - barGap * (points.length - 1)) / points.length;
          const barHeight = Math.max(2, (p.score / 100) * (height - 4));
          return (
            <Rect
              key={p.timestamp}
              x={i * (barWidth + barGap)}
              y={height - barHeight}
              width={barWidth}
              height={barHeight}
              rx={1.5}
              fill={levelColor(p.level)}
              opacity={0.9}
            />
          );
        })}
      </Svg>
      {showLabels && (
        <View style={{ flexDirection: 'row', justifyContent: 'space-between', marginTop: spacing.xs }}>
          <Text style={typography.caption}>{formatHour(points[0].timestamp)}</Text>
          <Text style={typography.caption}>{formatHour(points[Math.floor(points.length / 2)].timestamp)}</Text>
          <Text style={typography.caption}>{formatHour(points[points.length - 1].timestamp)}</Text>
        </View>
      )}
    </View>
  );
}

/** Joins a value and unit, with a space only for word units like "hPa" (not "%" or "°F"). */
function withUnit(value: number, unit: string): string {
  const sep = /^[a-zA-Z]/.test(unit) ? ' ' : '';
  return `${value.toFixed(0)}${sep}${unit}`;
}

/**
 * Minimal area chart for a weather trend (pressure, humidity, temperature) over a day.
 * Shows the high/low range in words and a real start/mid/end time axis so the
 * direction of change over the day is easy to read at a glance.
 */
export function TrendLine({
  values,
  timestamps,
  height = 96,
  color = colors.accent,
  unit,
}: {
  values: number[];
  timestamps: string[];
  height?: number;
  color?: string;
  unit: string;
}) {
  const gradientId = `trend-grad-${React.useId().replace(/[^a-zA-Z0-9]/g, '')}`;

  if (values.length < 2) return null;

  const width = 100;
  const min = Math.min(...values);
  const max = Math.max(...values);
  const range = max - min || 1;
  const pad = 8;

  const x = (i: number) => (i / (values.length - 1)) * width;
  const y = (v: number) => pad + (1 - (v - min) / range) * (height - pad * 2);
  const linePath = values
    .map((v, i) => `${i === 0 ? 'M' : 'L'} ${x(i).toFixed(2)} ${y(v).toFixed(2)}`)
    .join(' ');
  const areaPath = `${linePath} L ${width.toFixed(2)} ${height} L 0 ${height} Z`;

  const midIndex = Math.floor((timestamps.length - 1) / 2);

  return (
    <View>
      <Text style={[typography.caption, { marginBottom: spacing.xs }]}>
        High {withUnit(max, unit)}
        <Text style={{ color: colors.border }}>{'   ·   '}</Text>
        Low {withUnit(min, unit)}
      </Text>

      <Svg width="100%" height={height} viewBox={`0 0 ${width} ${height}`} preserveAspectRatio="none">
        <Defs>
          <LinearGradient id={gradientId} x1="0" y1="0" x2="0" y2="1">
            <Stop offset="0" stopColor={color} stopOpacity={0.28} />
            <Stop offset="1" stopColor={color} stopOpacity={0} />
          </LinearGradient>
        </Defs>
        <Path d={areaPath} fill={`url(#${gradientId})`} />
        <Path
          d={linePath}
          stroke={color}
          strokeWidth={2}
          fill="none"
          strokeLinejoin="round"
          strokeLinecap="round"
        />
      </Svg>

      <View style={{ flexDirection: 'row', justifyContent: 'space-between', marginTop: spacing.xs }}>
        <Text style={typography.caption}>{formatHour(timestamps[0])}</Text>
        <Text style={typography.caption}>{formatHour(timestamps[midIndex])}</Text>
        <Text style={typography.caption}>{formatHour(timestamps[timestamps.length - 1])}</Text>
      </View>
    </View>
  );
}

/**
 * Overlays one line per pain type across an attack, on a fixed 1-10 intensity scale,
 * so users can see how each kind of pain rose and fell over time. A single reading is
 * shown as dots; the legend lists each pain type and its latest intensity.
 */
export function PainTimelineChart({
  readings,
  allTypes,
  height = 150,
}: {
  readings: PainReading[];
  allTypes: string[];
  height?: number;
}) {
  if (readings.length === 0) return null;

  const width = 100;
  const padX = 2.5;
  const padY = 10;

  const times = readings.map((r) => new Date(r.recordedAt).getTime());
  const tMin = Math.min(...times);
  const tMax = Math.max(...times);
  const tRange = tMax - tMin || 1;

  const x = (t: number) =>
    readings.length === 1 ? width / 2 : padX + ((t - tMin) / tRange) * (width - padX * 2);
  const y = (intensity: number) => padY + (1 - (intensity - 1) / 9) * (height - padY * 2);

  const gridLines = [10, 7, 4, 1];

  return (
    <View>
      <Svg width="100%" height={height} viewBox={`0 0 ${width} ${height}`} preserveAspectRatio="none">
        {gridLines.map((g) => (
          <Line
            key={g}
            x1={0}
            y1={y(g)}
            x2={width}
            y2={y(g)}
            stroke={colors.border}
            strokeWidth={0.5}
            opacity={0.5}
          />
        ))}
        {allTypes.map((type) => {
          const points = readings
            .map((r) => {
              const entry = r.entries.find((e) => e.type === type);
              return entry ? { t: new Date(r.recordedAt).getTime(), v: entry.intensity } : null;
            })
            .filter((p): p is { t: number; v: number } => p !== null);
          if (points.length === 0) return null;
          const color = painColor(type, allTypes);
          const path = points
            .map((p, i) => `${i === 0 ? 'M' : 'L'} ${x(p.t).toFixed(2)} ${y(p.v).toFixed(2)}`)
            .join(' ');
          return (
            <React.Fragment key={type}>
              {points.length > 1 && (
                <Path d={path} stroke={color} strokeWidth={2} fill="none" strokeLinejoin="round" strokeLinecap="round" />
              )}
              {points.map((p) => (
                <Circle key={p.t} cx={x(p.t)} cy={y(p.v)} r={2.6} fill={color} />
              ))}
            </React.Fragment>
          );
        })}
      </Svg>

      <View style={{ flexDirection: 'row', justifyContent: 'space-between', marginTop: spacing.xs }}>
        <Text style={typography.caption}>{formatHour(readings[0].recordedAt)}</Text>
        <Text style={typography.caption}>Intensity 1–10</Text>
        <Text style={typography.caption}>{formatHour(readings[readings.length - 1].recordedAt)}</Text>
      </View>

      <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, marginTop: spacing.sm }}>
        {allTypes.map((type) => {
          const latest = [...readings]
            .reverse()
            .map((r) => r.entries.find((e) => e.type === type))
            .find((e) => e !== undefined);
          return (
            <View key={type} style={{ flexDirection: 'row', alignItems: 'center', gap: 5 }}>
              <View
                style={{ width: 9, height: 9, borderRadius: 4.5, backgroundColor: painColor(type, allTypes) }}
              />
              <Text style={typography.caption}>
                {PAIN_TYPE_LABELS[type] ?? type}
                {latest ? ` · now ${latest.intensity}` : ''}
              </Text>
            </View>
          );
        })}
      </View>
    </View>
  );
}

export function formatHour(iso: string): string {
  const date = new Date(iso);
  const hour = date.getHours();
  const period = hour >= 12 ? 'PM' : 'AM';
  const display = hour % 12 === 0 ? 12 : hour % 12;
  return `${display} ${period}`;
}
