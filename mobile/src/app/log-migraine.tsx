import { useQueryClient } from '@tanstack/react-query';
import { useRouter } from 'expo-router';
import React, { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { Button, Card, ChipGroup, SectionTitle } from '@/components/ui';
import { api } from '@/lib/api';
import {
  IMPACT_OPTIONS,
  MEDICATION_OPTIONS,
  PAIN_LOCATION_OPTIONS,
  RELIEF_OPTIONS,
  SYMPTOM_OPTIONS,
  TRIGGER_OPTIONS,
} from '@/lib/options';
import { colors, radii, spacing, typography } from '@/lib/theme';
import type { MigraineEvent, PainLocation } from '@/lib/types';

/**
 * Designed for someone mid-attack: severity + timing is enough to save.
 * Everything else is optional and collapsed behind "Add more details".
 */
export default function LogMigraine() {
  const router = useRouter();
  const queryClient = useQueryClient();

  const [severity, setSeverity] = useState(5);
  const [whenStarted, setWhenStarted] = useState<'now' | '1h' | '3h' | 'today'>('now');
  const [symptoms, setSymptoms] = useState<string[]>([]);
  const [showDetails, setShowDetails] = useState(false);
  const [painLocation, setPainLocation] = useState<PainLocation | null>(null);
  const [triggers, setTriggers] = useState<string[]>([]);
  const [medications, setMedications] = useState<string[]>([]);
  const [relief, setRelief] = useState<string[]>([]);
  const [impact, setImpact] = useState<string[]>([]);
  const [notes, setNotes] = useState('');
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [newEventId, setNewEventId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const toggle = (list: string[], set: (v: string[]) => void) => (key: string) =>
    set(list.includes(key) ? list.filter((k) => k !== key) : [...list, key]);

  const startTime = () => {
    const now = new Date();
    if (whenStarted === '1h') now.setHours(now.getHours() - 1);
    if (whenStarted === '3h') now.setHours(now.getHours() - 3);
    if (whenStarted === 'today') now.setHours(now.getHours() - 6);
    return now.toISOString();
  };

  const save = async () => {
    setSaving(true);
    setError(null);
    try {
      const created = await api<MigraineEvent>('/migraine-events', {
        method: 'POST',
        body: {
          startTime: startTime(),
          severity,
          painLocation: painLocation ?? undefined,
          symptoms,
          suspectedTriggers: triggers,
          medications,
          reliefMethods: relief,
          impactFlags: impact,
          notes: notes.trim() || undefined,
        },
      });
      await queryClient.invalidateQueries({ queryKey: ['calendar'] });
      await queryClient.invalidateQueries({ queryKey: ['insights'] });
      setNewEventId(created.id);
      setSaved(true);
    } catch {
      setError("Couldn't save right now. Your entry is still on screen — try again in a moment.");
    } finally {
      setSaving(false);
    }
  };

  if (saved) {
    return (
      <View style={[styles.container, { justifyContent: 'center', padding: spacing.lg }]}>
        <Text style={[typography.title, { textAlign: 'center', marginBottom: spacing.sm }]}>Logged.</Text>
        <Text style={[typography.secondary, { textAlign: 'center', marginBottom: spacing.lg }]}>
          Weather conditions were saved automatically. Take care of yourself — you can add details later
          from the calendar.
        </Text>
        {newEventId && (
          <Button
            title="Track pain over time"
            variant="secondary"
            onPress={() => router.replace(`/event/${newEventId}`)}
            style={{ marginBottom: spacing.sm }}
          />
        )}
        <Button title="Done" onPress={() => router.back()} />
      </View>
    );
  }

  return (
    <ScrollView style={styles.container} contentContainerStyle={{ padding: spacing.lg, paddingBottom: spacing.xl }}>
      <SectionTitle>How severe is it?</SectionTitle>
      <View style={styles.severityRow}>
        {Array.from({ length: 10 }, (_, i) => i + 1).map((n) => (
          <Pressable
            key={n}
            accessibilityRole="button"
            accessibilityLabel={`Severity ${n} of 10`}
            style={[styles.severityDot, severity === n && styles.severityDotActive]}
            onPress={() => setSeverity(n)}>
            <Text style={[styles.severityText, severity === n && styles.severityTextActive]}>{n}</Text>
          </Pressable>
        ))}
      </View>
      <Text style={[typography.secondary, { marginBottom: spacing.lg }]}>
        {severity <= 3 ? 'Mild' : severity <= 6 ? 'Moderate' : severity <= 8 ? 'Severe' : 'Worst pain'}
      </Text>

      <SectionTitle>When did it start?</SectionTitle>
      <View style={{ marginBottom: spacing.lg }}>
        <ChipGroup
          options={[
            { key: 'now', label: 'Just now' },
            { key: '1h', label: '~1 hour ago' },
            { key: '3h', label: '~3 hours ago' },
            { key: 'today', label: 'Earlier today' },
          ]}
          selected={[whenStarted]}
          onToggle={(key) => setWhenStarted(key as typeof whenStarted)}
        />
      </View>

      <SectionTitle>Symptoms</SectionTitle>
      <View style={{ marginBottom: spacing.lg }}>
        <ChipGroup options={SYMPTOM_OPTIONS} selected={symptoms} onToggle={toggle(symptoms, setSymptoms)} />
      </View>

      {!showDetails ? (
        <Button title="Add more details (optional)" variant="secondary" onPress={() => setShowDetails(true)} />
      ) : (
        <Card style={{ marginBottom: spacing.md, gap: spacing.md }}>
          <View>
            <SectionTitle>Pain location</SectionTitle>
            <ChipGroup
              options={PAIN_LOCATION_OPTIONS}
              selected={painLocation ? [painLocation] : []}
              onToggle={(key) => setPainLocation(key === painLocation ? null : (key as PainLocation))}
            />
          </View>
          <View>
            <SectionTitle>Possible triggers</SectionTitle>
            <ChipGroup options={TRIGGER_OPTIONS} selected={triggers} onToggle={toggle(triggers, setTriggers)} />
          </View>
          <View>
            <SectionTitle>Medication taken</SectionTitle>
            <ChipGroup options={MEDICATION_OPTIONS} selected={medications} onToggle={toggle(medications, setMedications)} />
          </View>
          <View>
            <SectionTitle>Relief methods</SectionTitle>
            <ChipGroup options={RELIEF_OPTIONS} selected={relief} onToggle={toggle(relief, setRelief)} />
          </View>
          <View>
            <SectionTitle>Did it get in the way of…</SectionTitle>
            <ChipGroup options={IMPACT_OPTIONS} selected={impact} onToggle={toggle(impact, setImpact)} />
          </View>
          <View>
            <SectionTitle>Notes</SectionTitle>
            <TextInput
              style={styles.notes}
              multiline
              placeholder="Anything else worth remembering…"
              placeholderTextColor={colors.textMuted}
              value={notes}
              onChangeText={setNotes}
            />
          </View>
        </Card>
      )}

      {error && <Text style={{ color: colors.danger, marginTop: spacing.md }}>{error}</Text>}

      <Button title="Save" onPress={save} loading={saving} style={{ marginTop: spacing.lg }} />
      <Text style={[typography.caption, { textAlign: 'center', marginTop: spacing.sm }]}>
        Current weather conditions are attached automatically.
      </Text>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  severityRow: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 6,
    marginBottom: spacing.sm,
  },
  severityDot: {
    width: 44,
    height: 44,
    borderRadius: radii.sm,
    backgroundColor: colors.surface,
    borderWidth: 1,
    borderColor: colors.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
  severityDotActive: {
    backgroundColor: colors.accentDim,
    borderColor: colors.accent,
  },
  severityText: {
    color: colors.textSecondary,
    fontSize: 16,
  },
  severityTextActive: {
    color: colors.textPrimary,
    fontWeight: '700',
  },
  notes: {
    backgroundColor: colors.surfaceRaised,
    borderRadius: radii.sm,
    borderWidth: 1,
    borderColor: colors.border,
    color: colors.textPrimary,
    fontSize: 16,
    padding: spacing.md,
    minHeight: 80,
    textAlignVertical: 'top',
  },
});
