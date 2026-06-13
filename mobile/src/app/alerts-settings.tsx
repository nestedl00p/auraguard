import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import React from 'react';
import { Pressable, ScrollView, StyleSheet, Switch, Text, View } from 'react-native';
import { Button, Card, ChipGroup, SectionTitle } from '@/components/ui';
import { api } from '@/lib/api';
import { registerForPushNotifications } from '@/lib/notifications';
import { TRIGGER_OPTIONS } from '@/lib/options';
import { colors, radii, spacing, typography } from '@/lib/theme';
import type { SettingsDto } from '@/lib/types';

const THRESHOLDS = [
  { value: 40, label: 'More alerts', hint: 'Moderate risk and up (40+)' },
  { value: 60, label: 'Balanced', hint: 'High risk and up (60+)' },
  { value: 80, label: 'Fewer alerts', hint: 'Very high risk only (80+)' },
];

const QUIET_PRESETS = [
  { key: 'day', label: '8 AM – 9 PM', start: '08:00', end: '21:00' },
  { key: 'morning', label: '7 AM – 12 PM', start: '07:00', end: '12:00' },
  { key: 'evening', label: '4 PM – 10 PM', start: '16:00', end: '22:00' },
  { key: 'any', label: 'Anytime', start: '00:00', end: '23:59' },
];

export default function AlertsSettings() {
  const queryClient = useQueryClient();

  const settings = useQuery({
    queryKey: ['settings'],
    queryFn: () => api<SettingsDto>('/settings'),
  });

  const update = useMutation({
    mutationFn: (body: Partial<SettingsDto>) => api<SettingsDto>('/settings', { method: 'PUT', body }),
    onSuccess: (data) => queryClient.setQueryData(['settings'], data),
  });

  const s = settings.data;
  if (!s) return <View style={styles.container} />;

  const weatherTriggerKeys: string[] = TRIGGER_OPTIONS.slice(0, 7).map((t) => t.key);
  const activeQuietPreset =
    QUIET_PRESETS.find((p) => p.start === s.notificationStartTime && p.end === s.notificationEndTime)?.key ??
    'custom';

  return (
    <ScrollView style={styles.container} contentContainerStyle={{ padding: spacing.lg, paddingBottom: spacing.xl }}>
      <Card style={{ marginBottom: spacing.md }}>
        <View style={styles.row}>
          <View style={{ flex: 1, paddingRight: spacing.md }}>
            <SectionTitle style={{ marginBottom: 2 }}>Risk alerts</SectionTitle>
            <Text style={typography.secondary}>
              A gentle heads-up when conditions may raise your risk.
            </Text>
          </View>
          <Switch
            value={s.notificationsEnabled}
            onValueChange={async (value) => {
              update.mutate({ notificationsEnabled: value });
              if (value) await registerForPushNotifications();
            }}
            trackColor={{ true: colors.accentDim }}
            thumbColor={s.notificationsEnabled ? colors.accent : colors.textMuted}
          />
        </View>
      </Card>

      {s.notificationsEnabled && (
        <>
          <Card style={{ marginBottom: spacing.md }}>
            <SectionTitle>Alert me when risk reaches</SectionTitle>
            {THRESHOLDS.map((t) => (
              <Pressable
                key={t.value}
                style={[styles.option, s.riskAlertThreshold === t.value && styles.optionActive]}
                onPress={() => update.mutate({ riskAlertThreshold: t.value })}>
                <Text style={typography.body}>{t.label}</Text>
                <Text style={typography.caption}>{t.hint}</Text>
              </Pressable>
            ))}
          </Card>

          <Card style={{ marginBottom: spacing.md }}>
            <SectionTitle>Allowed hours</SectionTitle>
            <Text style={[typography.secondary, { marginBottom: spacing.sm }]}>
              Alerts stay quiet outside this window.
            </Text>
            <ChipGroup
              options={QUIET_PRESETS.map((p) => ({ key: p.key, label: p.label }))}
              selected={[activeQuietPreset]}
              onToggle={(key) => {
                const preset = QUIET_PRESETS.find((p) => p.key === key);
                if (preset) {
                  update.mutate({
                    notificationStartTime: preset.start,
                    notificationEndTime: preset.end,
                  });
                }
              }}
            />
          </Card>

          <Card style={{ marginBottom: spacing.md }}>
            <SectionTitle>At most</SectionTitle>
            <View style={{ flexDirection: 'row', gap: spacing.sm }}>
              {[1, 2, 3, 5].map((n) => (
                <Pressable
                  key={n}
                  style={[styles.countOption, s.maxAlertsPerDay === n && styles.optionActive]}
                  onPress={() => update.mutate({ maxAlertsPerDay: n })}>
                  <Text style={typography.body}>{n}</Text>
                </Pressable>
              ))}
            </View>
            <Text style={[typography.caption, { marginTop: spacing.sm }]}>alerts per day</Text>
          </Card>

          <Card style={{ marginBottom: spacing.md }}>
            <SectionTitle>Weather triggers I care about</SectionTitle>
            <Text style={[typography.secondary, { marginBottom: spacing.sm }]}>
              Used to tailor alert wording and, in a future update, which factors can trigger an alert.
            </Text>
            <ChipGroup
              options={TRIGGER_OPTIONS.slice(0, 7)}
              selected={s.knownTriggers.filter((t) => weatherTriggerKeys.includes(t))}
              onToggle={(key) => {
                const next = s.knownTriggers.includes(key)
                  ? s.knownTriggers.filter((t) => t !== key)
                  : [...s.knownTriggers, key];
                update.mutate({ knownTriggers: next });
              }}
            />
          </Card>

          <Button
            title="Send a test notification"
            variant="secondary"
            onPress={() => void api('/notifications/test', { method: 'POST' }).catch(() => undefined)}
          />
        </>
      )}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  row: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  option: {
    paddingVertical: 12,
    paddingHorizontal: spacing.md,
    borderRadius: radii.sm,
    borderWidth: 1,
    borderColor: colors.border,
    marginBottom: spacing.sm,
  },
  optionActive: {
    borderColor: colors.accent,
    backgroundColor: 'rgba(94, 211, 200, 0.08)',
  },
  countOption: {
    width: 56,
    height: 48,
    borderRadius: radii.sm,
    borderWidth: 1,
    borderColor: colors.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
});
