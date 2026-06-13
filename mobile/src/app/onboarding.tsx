import { useRouter } from 'expo-router';
import React, { useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { LocationPicker, type PickedLocation } from '@/components/LocationPicker';
import { Button, Chip, ChipGroup } from '@/components/ui';
import { api } from '@/lib/api';
import { useAuth } from '@/lib/auth';
import { registerForPushNotifications } from '@/lib/notifications';
import { FREQUENCY_OPTIONS, SYMPTOM_OPTIONS, TRIGGER_OPTIONS } from '@/lib/options';
import { colors, spacing, typography } from '@/lib/theme';
import type { UserDto } from '@/lib/types';

const TOTAL_STEPS = 6;

const QUIET_HOUR_PRESETS = [
  { key: 'day', label: '8 AM – 9 PM', start: '08:00', end: '21:00' },
  { key: 'morning', label: '7 AM – 12 PM', start: '07:00', end: '12:00' },
  { key: 'evening', label: '4 PM – 10 PM', start: '16:00', end: '22:00' },
  { key: 'any', label: 'Anytime', start: '00:00', end: '23:59' },
];

export default function Onboarding() {
  const router = useRouter();
  const setUser = useAuth((s) => s.setUser);

  const [step, setStep] = useState(0);
  const [frequency, setFrequency] = useState<string | null>(null);
  const [suspectsWeather, setSuspectsWeather] = useState<string | null>(null);
  const [triggers, setTriggers] = useState<string[]>([]);
  const [symptoms, setSymptoms] = useState<string[]>([]);
  const [location, setLocation] = useState<PickedLocation | null>(null);
  const [notificationsWanted, setNotificationsWanted] = useState(true);
  const [quietPreset, setQuietPreset] = useState('day');
  const [saving, setSaving] = useState(false);

  const toggle = (list: string[], set: (v: string[]) => void) => (key: string) =>
    set(list.includes(key) ? list.filter((k) => k !== key) : [...list, key]);

  const finish = async () => {
    setSaving(true);
    try {
      const preset = QUIET_HOUR_PRESETS.find((p) => p.key === quietPreset) ?? QUIET_HOUR_PRESETS[0];
      await api('/settings', {
        method: 'PUT',
        body: {
          migraineFrequency: frequency ?? 'Unknown',
          suspectsWeatherTrigger: suspectsWeather !== 'no',
          knownTriggers: triggers,
          typicalSymptoms: symptoms,
          homeLatitude: location?.lat,
          homeLongitude: location?.lon,
          homeLabel: location?.label,
          notificationsEnabled: notificationsWanted,
          notificationStartTime: preset.start,
          notificationEndTime: preset.end,
          onboardingCompleted: true,
          timezone: Intl.DateTimeFormat().resolvedOptions().timeZone,
        },
      });
      if (notificationsWanted) {
        await registerForPushNotifications();
      }
      const user = await api<UserDto>('/me');
      setUser(user);
      router.replace('/(tabs)');
    } finally {
      setSaving(false);
    }
  };

  const steps: { title: string; subtitle: string; content: React.ReactNode; canSkip?: boolean }[] = [
    {
      title: 'How often do you get migraines?',
      subtitle: "A rough guess is fine — there are no wrong answers.",
      content: (
        <View style={{ gap: spacing.sm }}>
          {FREQUENCY_OPTIONS.map((option) => (
            <Chip
              key={option.key}
              label={option.label}
              selected={frequency === option.key}
              onPress={() => setFrequency(option.key)}
            />
          ))}
        </View>
      ),
      canSkip: true,
    },
    {
      title: 'Do you suspect weather plays a role?',
      subtitle: 'Many people notice a link with pressure changes, storms, or humidity.',
      content: (
        <View style={{ gap: spacing.sm }}>
          <Chip label="Yes, I think so" selected={suspectsWeather === 'yes'} onPress={() => setSuspectsWeather('yes')} />
          <Chip label="Maybe — I want to find out" selected={suspectsWeather === 'maybe'} onPress={() => setSuspectsWeather('maybe')} />
          <Chip label="Not sure / no" selected={suspectsWeather === 'no'} onPress={() => setSuspectsWeather('no')} />
        </View>
      ),
      canSkip: true,
    },
    {
      title: 'Which triggers do you know or suspect?',
      subtitle: "Select any that apply. It's okay to guess — AuraGuard learns with you.",
      content: <ChipGroup options={TRIGGER_OPTIONS} selected={triggers} onToggle={toggle(triggers, setTriggers)} />,
      canSkip: true,
    },
    {
      title: 'What symptoms do you usually experience?',
      subtitle: 'This helps tailor your log so it stays fast when it matters.',
      content: <ChipGroup options={SYMPTOM_OPTIONS} selected={symptoms} onToggle={toggle(symptoms, setSymptoms)} />,
      canSkip: true,
    },
    {
      title: 'Where is home?',
      subtitle: 'AuraGuard uses your home location to fetch local weather. It is never shared.',
      content: <LocationPicker value={location} onPicked={setLocation} />,
      canSkip: true,
    },
    {
      title: 'Want a gentle heads-up?',
      subtitle: 'We can notify you when conditions may raise your risk. You control when and how often.',
      content: (
        <View style={{ gap: spacing.md }}>
          <View style={{ gap: spacing.sm }}>
            <Chip
              label="Yes, send me risk alerts"
              selected={notificationsWanted}
              onPress={() => setNotificationsWanted(true)}
            />
            <Chip
              label="Not now"
              selected={!notificationsWanted}
              onPress={() => setNotificationsWanted(false)}
            />
          </View>
          {notificationsWanted && (
            <View>
              <Text style={[typography.secondary, { marginBottom: spacing.sm }]}>
                When are notifications okay?
              </Text>
              <ChipGroup
                options={QUIET_HOUR_PRESETS.map((p) => ({ key: p.key, label: p.label }))}
                selected={[quietPreset]}
                onToggle={setQuietPreset}
              />
            </View>
          )}
        </View>
      ),
    },
  ];

  const current = steps[step];
  const isLast = step === TOTAL_STEPS - 1;

  return (
    <SafeAreaView style={styles.container}>
      <View style={styles.progress}>
        {steps.map((_, i) => (
          <View key={i} style={[styles.dot, i <= step && styles.dotActive]} />
        ))}
      </View>

      <ScrollView contentContainerStyle={styles.content}>
        <Text style={typography.title}>{current.title}</Text>
        <Text style={[typography.secondary, { marginTop: spacing.sm, marginBottom: spacing.lg }]}>
          {current.subtitle}
        </Text>
        {current.content}
      </ScrollView>

      <View style={styles.footer}>
        <Button
          title={isLast ? "I'm all set" : 'Continue'}
          onPress={() => (isLast ? void finish() : setStep(step + 1))}
          loading={saving}
        />
        <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
          {step > 0 ? (
            <Button title="Back" variant="ghost" onPress={() => setStep(step - 1)} />
          ) : (
            <View />
          )}
          {!isLast && current.canSkip && (
            <Button title="Skip" variant="ghost" onPress={() => setStep(step + 1)} />
          )}
        </View>
      </View>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  progress: {
    flexDirection: 'row',
    gap: 6,
    paddingHorizontal: spacing.lg,
    paddingTop: spacing.md,
  },
  dot: {
    flex: 1,
    height: 4,
    borderRadius: 2,
    backgroundColor: colors.surfaceRaised,
  },
  dotActive: {
    backgroundColor: colors.accent,
  },
  content: {
    padding: spacing.lg,
  },
  footer: {
    padding: spacing.lg,
    paddingTop: 0,
    gap: spacing.xs,
  },
});
