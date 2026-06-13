import { useQuery } from '@tanstack/react-query';
import { useRouter } from 'expo-router';
import React, { useState } from 'react';
import { Pressable, RefreshControl, ScrollView, StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { HourlyRiskBars } from '@/components/charts';
import { RiskRing } from '@/components/RiskRing';
import { Button, Card, EmptyState, SectionTitle } from '@/components/ui';
import { api, ApiError } from '@/lib/api';
import { PREP_CHECKLIST } from '@/lib/options';
import { colors, radii, spacing, typography } from '@/lib/theme';
import type { HourlyRiskPoint, RiskSummary } from '@/lib/types';

export default function Home() {
  const router = useRouter();

  const summary = useQuery({
    queryKey: ['risk', 'summary'],
    queryFn: () => api<RiskSummary>('/risk/summary'),
    retry: (count, error) => !(error instanceof ApiError && error.status === 400) && count < 2,
  });

  const hourly = useQuery({
    queryKey: ['risk', 'hourly', 12],
    queryFn: () => api<HourlyRiskPoint[]>('/risk/hourly?hours=12'),
    enabled: summary.isSuccess,
  });

  const needsLocation = summary.error instanceof ApiError && summary.error.status === 400;
  const current = summary.data?.current;
  const showChecklist = current && (current.level === 'High' || current.level === 'VeryHigh');

  return (
    <SafeAreaView style={styles.container} edges={['top']}>
      <ScrollView
        contentContainerStyle={styles.content}
        refreshControl={
          <RefreshControl
            refreshing={summary.isRefetching}
            onRefresh={() => void summary.refetch()}
            tintColor={colors.accent}
          />
        }>
        <Text style={styles.brand}>AuraGuard</Text>
        <Text style={[typography.secondary, { marginBottom: spacing.lg }]}>
          {new Date().toLocaleDateString(undefined, { weekday: 'long', month: 'long', day: 'numeric' })}
        </Text>

        {needsLocation && (
          <EmptyState
            title="Set your home location"
            body="AuraGuard needs a home location to build your local risk forecast. You can set it from your Profile."
          />
        )}

        {current && (
          <>
            <View style={{ alignItems: 'center', marginBottom: spacing.lg }}>
              <Text style={styles.ringTitle}>Today&apos;s migraine risk</Text>
              <Text style={styles.ringSubtitle}>
                A 0–100 estimate based on your local weather
              </Text>
              <RiskRing score={current.score} level={current.level} />
            </View>

            <Card style={{ marginBottom: spacing.md }}>
              <Text style={typography.body}>{current.explanation}</Text>
              {summary.data?.headline && (
                <Text style={[typography.secondary, { marginTop: spacing.sm }]}>{summary.data.headline}</Text>
              )}
            </Card>

            {current.factors.length > 0 && (
              <View style={styles.factorRow}>
                {current.factors.map((factor) => (
                  <View key={factor.factor} style={styles.factorPill}>
                    <Text style={styles.factorText}>{factorLabel(factor.factor)}</Text>
                  </View>
                ))}
              </View>
            )}

            {hourly.data && hourly.data.length > 0 && (
              <Card style={{ marginBottom: spacing.md }}>
                <SectionTitle>Next 12 hours</SectionTitle>
                <HourlyRiskBars points={hourly.data} />
                <Pressable onPress={() => router.push('/forecast')}>
                  <Text style={styles.link}>See full forecast →</Text>
                </Pressable>
              </Card>
            )}

            {showChecklist && <PrepChecklist />}
          </>
        )}

        {summary.isError && !needsLocation && (
          <EmptyState
            title="Couldn't load your forecast"
            body="Check that the AuraGuard backend is running, then pull down to retry."
          />
        )}
      </ScrollView>

      <View style={styles.logButtonWrap}>
        <Button title="Log Migraine Now" onPress={() => router.push('/log-migraine')} />
      </View>
    </SafeAreaView>
  );
}

function PrepChecklist() {
  const [done, setDone] = useState<string[]>([]);

  return (
    <Card style={{ marginBottom: spacing.md }}>
      <SectionTitle>Your risk is elevated — consider preparing early</SectionTitle>
      <Text style={[typography.secondary, { marginBottom: spacing.md }]}>
        These are gentle wellness suggestions, not medical advice.
      </Text>
      {PREP_CHECKLIST.map((item) => {
        const checked = done.includes(item);
        return (
          <Pressable
            key={item}
            accessibilityRole="checkbox"
            accessibilityState={{ checked }}
            style={styles.checkRow}
            onPress={() => setDone(checked ? done.filter((d) => d !== item) : [...done, item])}>
            <View style={[styles.checkbox, checked && styles.checkboxDone]}>
              {checked && <Text style={{ color: '#0C1220', fontWeight: '700' }}>✓</Text>}
            </View>
            <Text style={[typography.body, checked && { color: colors.textMuted }]}>{item}</Text>
          </Pressable>
        );
      })}
    </Card>
  );
}

function factorLabel(factor: string): string {
  const labels: Record<string, string> = {
    pressure_drop_6h: 'Pressure ↓',
    pressure_drop_12h: 'Pressure ↓ (slow)',
    humidity_rise: 'Humidity ↑',
    temperature_swing: 'Temp swing',
    storm: 'Storm likely',
    wind: 'Strong wind',
    air_quality: 'Air quality',
    pollen: 'Pollen',
  };
  return labels[factor] ?? factor;
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  content: {
    padding: spacing.lg,
    paddingBottom: 110,
  },
  brand: {
    fontSize: 14,
    fontWeight: '700',
    color: colors.accent,
    letterSpacing: 2,
    textTransform: 'uppercase',
  },
  ringTitle: {
    fontSize: 18,
    fontWeight: '700',
    color: colors.textPrimary,
    textAlign: 'center',
  },
  ringSubtitle: {
    fontSize: 13,
    color: colors.textMuted,
    textAlign: 'center',
    marginTop: 2,
    marginBottom: spacing.md,
  },
  factorRow: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: spacing.sm,
    marginBottom: spacing.md,
  },
  factorPill: {
    backgroundColor: colors.surfaceRaised,
    borderRadius: radii.full,
    paddingHorizontal: 12,
    paddingVertical: 7,
    borderWidth: 1,
    borderColor: colors.border,
  },
  factorText: {
    color: colors.textSecondary,
    fontSize: 14,
  },
  link: {
    color: colors.accent,
    fontSize: 15,
    marginTop: spacing.sm,
  },
  logButtonWrap: {
    position: 'absolute',
    left: spacing.lg,
    right: spacing.lg,
    bottom: spacing.lg,
  },
  checkRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.sm,
    paddingVertical: 9,
  },
  checkbox: {
    width: 26,
    height: 26,
    borderRadius: 7,
    borderWidth: 1.5,
    borderColor: colors.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
  checkboxDone: {
    backgroundColor: colors.accent,
    borderColor: colors.accent,
  },
});
