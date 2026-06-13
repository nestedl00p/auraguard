import { useQuery } from '@tanstack/react-query';
import { useRouter } from 'expo-router';
import React, { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { HourlyRiskBars, TrendLine } from '@/components/charts';
import { Card, EmptyState, SectionTitle } from '@/components/ui';
import { api, ApiError } from '@/lib/api';
import { useAuth } from '@/lib/auth';
import { colors, radii, spacing, typography } from '@/lib/theme';
import type { HourlyRiskPoint, SettingsDto, WeatherPoint } from '@/lib/types';
import { formatTemperatureValues, preferredUnits } from '@/lib/units';

type DayKey = 0 | 1 | 2;

export default function Forecast() {
  const router = useRouter();
  const user = useAuth((s) => s.user);
  const isPremium = user?.isPremium ?? false;
  const [day, setDay] = useState<DayKey>(0);

  const hours = isPremium ? 72 : 24;

  const risk = useQuery({
    queryKey: ['risk', 'hourly', hours],
    queryFn: () => api<HourlyRiskPoint[]>(`/risk/hourly?hours=${hours}`),
    retry: (count, error) => !(error instanceof ApiError && error.status === 400) && count < 2,
  });

  const weather = useQuery({
    queryKey: ['weather', 'forecast', hours],
    queryFn: () => api<WeatherPoint[]>(`/weather/forecast?hours=${hours}`),
    enabled: risk.isSuccess,
  });

  const settings = useQuery({
    queryKey: ['settings'],
    queryFn: () => api<SettingsDto>('/settings'),
  });

  const needsLocation = risk.error instanceof ApiError && risk.error.status === 400;

  const dayStart = day * 24;
  const riskWindow = (risk.data ?? []).slice(dayStart, dayStart + 24);
  const weatherWindow = (weather.data ?? []).slice(dayStart, dayStart + 24);

  const peak = riskWindow.reduce<HourlyRiskPoint | null>(
    (max, p) => (max === null || p.score > max.score ? p : max),
    null,
  );

  return (
    <ScrollView style={styles.container} contentContainerStyle={styles.content}>
      <View style={styles.dayTabs}>
        {([0, 1, 2] as const).map((i) => {
          const locked = i > 0 && !isPremium;
          const active = day === i;
          return (
            <Pressable
              key={i}
              style={[styles.dayTab, active && styles.dayTabActive]}
              onPress={() => (locked ? router.push('/paywall') : setDay(i))}>
              <Text style={[styles.dayTabText, active && styles.dayTabTextActive]}>
                {dayTabLabel(i)}
                {locked ? ' 🔒' : ''}
              </Text>
              <Text style={[styles.dayTabDate, active && styles.dayTabDateActive]}>
                {dayTabDate(i)}
              </Text>
            </Pressable>
          );
        })}
      </View>

      {needsLocation && (
        <EmptyState
          title="Set your home location"
          body="AuraGuard needs a home location to build your forecast. You can set it from your Profile."
        />
      )}

      {riskWindow.length > 0 && (
        <Card style={{ marginBottom: spacing.md }}>
          <SectionTitle>Migraine risk by hour</SectionTitle>
          <Text style={styles.explainer}>
            Each bar is one hour. Taller, warmer bars mean a higher estimated migraine risk.
          </Text>
          {peak && peak.score > 30 && (
            <Text style={[typography.secondary, { marginBottom: spacing.sm }]}>
              Risk peaks around {new Date(peak.timestamp).toLocaleTimeString([], { hour: 'numeric' })} at{' '}
              {peak.score}/100.
            </Text>
          )}
          <HourlyRiskBars points={riskWindow} height={90} />
        </Card>
      )}

      {weatherWindow.length > 1 && (
        <>
          <Card style={{ marginBottom: spacing.md }}>
            <SectionTitle>Barometric pressure</SectionTitle>
            <Text style={styles.explainer}>
              The weight of the air around you. A rapid drop is one of the most common weather
              triggers — watch for the line falling sharply.
            </Text>
            <TrendLine
              values={weatherWindow.map((w) => w.pressureHpa)}
              timestamps={weatherWindow.map((w) => w.timestamp)}
              unit="hPa"
            />
          </Card>

          <Card style={{ marginBottom: spacing.md }}>
            <SectionTitle>Humidity</SectionTitle>
            <Text style={styles.explainer}>
              How much moisture is in the air. Sharp rises in humidity can trigger migraines for
              some people.
            </Text>
            <TrendLine
              values={weatherWindow.map((w) => w.humidityPercent)}
              timestamps={weatherWindow.map((w) => w.timestamp)}
              unit="%"
              color={colors.risk.Moderate}
            />
          </Card>

          <Card style={{ marginBottom: spacing.md }}>
            <SectionTitle>Temperature</SectionTitle>
            <Text style={styles.explainer}>
              The outdoor temperature. Big swings within a single day can be a trigger for some
              people.
            </Text>
            <TrendLine
              {...formatTemperatureValues(
                weatherWindow.map((w) => w.temperatureC),
                preferredUnits(settings.data),
              )}
              timestamps={weatherWindow.map((w) => w.timestamp)}
              color={colors.risk.High}
            />
          </Card>
        </>
      )}

      {!isPremium && (
        <Pressable onPress={() => router.push('/paywall')}>
          <Card style={styles.upsell}>
            <Text style={[typography.heading, { color: colors.accent }]}>See 72 hours ahead</Text>
            <Text style={[typography.secondary, { marginTop: spacing.xs }]}>
              AuraGuard Premium extends your outlook to 3 days so you can plan further ahead.
            </Text>
          </Card>
        </Pressable>
      )}
    </ScrollView>
  );
}

/** Primary label for a forecast day tab: Today, Tomorrow, then the weekday name. */
function dayTabLabel(offset: number): string {
  if (offset === 0) return 'Today';
  if (offset === 1) return 'Tomorrow';
  const d = new Date();
  d.setDate(d.getDate() + offset);
  return d.toLocaleDateString(undefined, { weekday: 'long' });
}

/** Calendar date subtitle (e.g. "Jun 15") shown under every day tab. */
function dayTabDate(offset: number): string {
  const d = new Date();
  d.setDate(d.getDate() + offset);
  return d.toLocaleDateString(undefined, { month: 'short', day: 'numeric' });
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  content: {
    padding: spacing.lg,
    paddingBottom: spacing.xl,
  },
  dayTabs: {
    flexDirection: 'row',
    backgroundColor: colors.surface,
    borderRadius: radii.sm,
    padding: 4,
    marginBottom: spacing.md,
    borderWidth: 1,
    borderColor: colors.border,
  },
  dayTab: {
    flex: 1,
    paddingVertical: 8,
    alignItems: 'center',
    borderRadius: radii.sm - 2,
  },
  dayTabActive: {
    backgroundColor: colors.surfaceRaised,
  },
  dayTabText: {
    color: colors.textMuted,
    fontSize: 15,
  },
  dayTabTextActive: {
    color: colors.textPrimary,
    fontWeight: '600',
  },
  dayTabDate: {
    color: colors.textMuted,
    fontSize: 11,
    marginTop: 1,
  },
  dayTabDateActive: {
    color: colors.textSecondary,
  },
  upsell: {
    borderColor: colors.accentDim,
    backgroundColor: 'rgba(94, 211, 200, 0.06)',
  },
  explainer: {
    ...typography.secondary,
    marginBottom: spacing.md,
  },
});
