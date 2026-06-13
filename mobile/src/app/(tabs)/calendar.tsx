import { useQuery } from '@tanstack/react-query';
import { useRouter } from 'expo-router';
import React, { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { Card, EmptyState, SectionTitle } from '@/components/ui';
import { api } from '@/lib/api';
import { colors, radii, spacing, typography } from '@/lib/theme';
import type { CalendarDay, CalendarMonth, MigraineEvent } from '@/lib/types';

function severityColor(severity: number): string {
  if (severity <= 3) return colors.risk.Low;
  if (severity <= 6) return colors.risk.Moderate;
  if (severity <= 8) return colors.risk.High;
  return colors.risk.VeryHigh;
}

function monthKey(offset: number): string {
  const d = new Date();
  d.setDate(1);
  d.setMonth(d.getMonth() + offset);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
}

export default function Calendar() {
  const router = useRouter();
  const [offset, setOffset] = useState(0);
  const [showRisk, setShowRisk] = useState(true);
  const [selected, setSelected] = useState<CalendarDay | null>(null);

  const month = monthKey(offset);
  const query = useQuery({
    queryKey: ['calendar', month],
    queryFn: () => api<CalendarMonth>(`/calendar?month=${month}`),
  });

  const dayEvents = useQuery({
    queryKey: ['migraine-events', selected?.date],
    queryFn: () =>
      api<MigraineEvent[]>(
        `/migraine-events?from=${selected!.date}T00:00:00.000Z&to=${selected!.date}T23:59:59.999Z`,
      ),
    enabled: !!selected && selected.migraineCount > 0,
  });

  const data = query.data;
  const firstDayDate = new Date(`${month}-01T00:00:00`);
  const leadingBlanks = firstDayDate.getDay();
  const monthLabel = firstDayDate.toLocaleDateString(undefined, { month: 'long', year: 'numeric' });
  const totalMigraines = data?.days.reduce((sum, d) => sum + d.migraineCount, 0) ?? 0;

  return (
    <ScrollView style={styles.container} contentContainerStyle={{ padding: spacing.lg, paddingBottom: spacing.xl }}>
      {data && data.migraineFreeStreakDays >= 3 && (
        <Card style={[styles.streak, { marginBottom: spacing.md }]}>
          <Text style={[typography.heading, { color: colors.risk.Low }]}>
            {data.migraineFreeStreakDays} days migraine-free
          </Text>
          <Text style={typography.secondary}>That&apos;s worth noticing.</Text>
        </Card>
      )}

      <View style={styles.monthNav}>
        <Pressable onPress={() => setOffset(offset - 1)} hitSlop={12}>
          <Text style={styles.navArrow}>‹</Text>
        </Pressable>
        <Text style={typography.heading}>{monthLabel}</Text>
        <Pressable onPress={() => offset < 0 && setOffset(offset + 1)} hitSlop={12}>
          <Text style={[styles.navArrow, offset >= 0 && { opacity: 0.25 }]}>›</Text>
        </Pressable>
      </View>

      <View style={styles.weekHeader}>
        {['S', 'M', 'T', 'W', 'T', 'F', 'S'].map((d, i) => (
          <Text key={i} style={styles.weekDay}>
            {d}
          </Text>
        ))}
      </View>

      <View style={styles.grid}>
        {Array.from({ length: leadingBlanks }).map((_, i) => (
          <View key={`blank-${i}`} style={styles.cell} />
        ))}
        {(data?.days ?? []).map((day) => {
          const riskOpacity =
            showRisk && day.peakRiskScore !== null ? Math.min(0.35, day.peakRiskScore / 250) : 0;
          return (
            <Pressable
              key={day.date}
              style={[styles.cell, { backgroundColor: `rgba(94, 211, 200, ${riskOpacity})` }]}
              onPress={() => setSelected(day)}>
              <Text style={styles.cellDate}>{Number(day.date.slice(-2))}</Text>
              <View style={styles.cellMarks}>
                {day.maxSeverity !== null && (
                  <View style={[styles.dot, { backgroundColor: severityColor(day.maxSeverity) }]} />
                )}
                {day.medicationTaken && <Text style={styles.medMark}>＋</Text>}
              </View>
            </Pressable>
          );
        })}
      </View>

      <Pressable onPress={() => setShowRisk(!showRisk)} style={{ marginTop: spacing.sm }}>
        <Text style={[typography.caption, { color: colors.accent }]}>
          {showRisk ? 'Hide' : 'Show'} weather risk overlay
        </Text>
      </Pressable>

      <View style={styles.legend}>
        {(
          [
            ['Mild', colors.risk.Low],
            ['Moderate', colors.risk.Moderate],
            ['Severe', colors.risk.High],
            ['Worst', colors.risk.VeryHigh],
          ] as const
        ).map(([label, color]) => (
          <View key={label} style={styles.legendItem}>
            <View style={[styles.dot, { backgroundColor: color }]} />
            <Text style={typography.caption}>{label}</Text>
          </View>
        ))}
        <View style={styles.legendItem}>
          <Text style={[styles.medMark, { fontSize: 12 }]}>＋</Text>
          <Text style={typography.caption}>Medication</Text>
        </View>
      </View>

      {selected && (
        <Card style={{ marginTop: spacing.md }}>
          <SectionTitle>
            {new Date(`${selected.date}T00:00:00`).toLocaleDateString(undefined, {
              weekday: 'long',
              month: 'long',
              day: 'numeric',
            })}
          </SectionTitle>
          <Text style={typography.body}>
            {selected.migraineCount === 0
              ? 'No migraines logged.'
              : `${selected.migraineCount} migraine${selected.migraineCount > 1 ? 's' : ''} logged` +
                (selected.maxSeverity !== null ? `, severity up to ${selected.maxSeverity}/10.` : '.')}
          </Text>
          {selected.peakRiskScore !== null && (
            <Text style={[typography.secondary, { marginTop: spacing.xs }]}>
              Peak weather risk that day: {selected.peakRiskScore}/100
            </Text>
          )}
          {selected.medicationTaken && (
            <Text style={[typography.secondary, { marginTop: spacing.xs }]}>Medication was taken.</Text>
          )}
          {(dayEvents.data ?? []).map((ev) => (
            <Pressable
              key={ev.id}
              style={styles.eventRow}
              onPress={() => router.push(`/event/${ev.id}`)}>
              <Text style={typography.body}>
                {new Date(ev.startTime).toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' })} ·
                severity {ev.severity}/10
              </Text>
              <Text style={styles.eventChevron}>›</Text>
            </Pressable>
          ))}
          {selected.migraineCount > 0 && (
            <Text style={[typography.caption, { marginTop: spacing.xs }]}>
              Tap a migraine to track pain over time.
            </Text>
          )}
        </Card>
      )}

      {data && totalMigraines === 0 && (
        <View style={{ marginTop: spacing.md }}>
          <EmptyState
            title="No migraines this month"
            body="When you log a migraine, it appears here with its severity and the weather conditions at the time."
          />
        </View>
      )}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  streak: {
    borderColor: 'rgba(127, 200, 169, 0.4)',
    backgroundColor: 'rgba(127, 200, 169, 0.07)',
  },
  monthNav: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: spacing.md,
  },
  navArrow: {
    fontSize: 30,
    color: colors.accent,
    paddingHorizontal: spacing.sm,
  },
  weekHeader: {
    flexDirection: 'row',
    marginBottom: spacing.xs,
  },
  weekDay: {
    flex: 1,
    textAlign: 'center',
    color: colors.textMuted,
    fontSize: 12,
  },
  grid: {
    flexDirection: 'row',
    flexWrap: 'wrap',
  },
  cell: {
    width: `${100 / 7}%`,
    aspectRatio: 0.95,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.sm,
  },
  cellDate: {
    color: colors.textSecondary,
    fontSize: 14,
  },
  cellMarks: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 2,
    height: 12,
  },
  dot: {
    width: 8,
    height: 8,
    borderRadius: 4,
  },
  medMark: {
    color: colors.textMuted,
    fontSize: 9,
  },
  legend: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: spacing.md,
    marginTop: spacing.md,
  },
  legendItem: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 5,
  },
  eventRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginTop: spacing.sm,
    paddingVertical: spacing.sm,
    paddingHorizontal: spacing.md,
    backgroundColor: colors.surfaceRaised,
    borderRadius: radii.sm,
  },
  eventChevron: {
    color: colors.accent,
    fontSize: 22,
  },
});
