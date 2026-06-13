import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useLocalSearchParams } from 'expo-router';
import React, { useMemo, useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { PainTimelineChart } from '@/components/charts';
import { Button, Card, ChipGroup, EmptyState, SectionTitle } from '@/components/ui';
import { api } from '@/lib/api';
import { PAIN_TYPE_LABELS, PAIN_TYPE_OPTIONS } from '@/lib/options';
import { colors, radii, spacing, typography } from '@/lib/theme';
import type { MigraineEvent, PainReading } from '@/lib/types';

function severityWord(severity: number): string {
  if (severity <= 3) return 'Mild';
  if (severity <= 6) return 'Moderate';
  if (severity <= 8) return 'Severe';
  return 'Worst pain';
}

function formatDuration(startIso: string, endIso: string | null): string {
  const start = new Date(startIso).getTime();
  const end = endIso ? new Date(endIso).getTime() : Date.now();
  const mins = Math.max(0, Math.round((end - start) / 60000));
  const h = Math.floor(mins / 60);
  const m = mins % 60;
  if (h === 0) return `${m}m`;
  return `${h}h ${m}m`;
}

function IntensityScale({ value, onChange }: { value: number; onChange: (n: number) => void }) {
  return (
    <View style={styles.scaleRow}>
      {Array.from({ length: 10 }, (_, i) => i + 1).map((n) => (
        <Pressable
          key={n}
          accessibilityRole="button"
          accessibilityLabel={`Intensity ${n} of 10`}
          onPress={() => onChange(n)}
          style={[styles.scaleDot, value === n && styles.scaleDotActive]}>
          <Text style={[styles.scaleText, value === n && styles.scaleTextActive]}>{n}</Text>
        </Pressable>
      ))}
    </View>
  );
}

export default function EventDetail() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const queryClient = useQueryClient();

  const [adding, setAdding] = useState(false);
  const [selected, setSelected] = useState<string[]>([]);
  const [intensities, setIntensities] = useState<Record<string, number>>({});
  const [note, setNote] = useState('');
  const [error, setError] = useState<string | null>(null);

  const event = useQuery({
    queryKey: ['migraine-event', id],
    queryFn: () => api<MigraineEvent>(`/migraine-events/${id}`),
    enabled: !!id,
  });

  const readings = useQuery({
    queryKey: ['pain-readings', id],
    queryFn: () => api<PainReading[]>(`/migraine-events/${id}/pain-readings`),
    enabled: !!id,
  });

  const allTypes = useMemo(() => {
    const types: string[] = [];
    (readings.data ?? []).forEach((r) =>
      r.entries.forEach((e) => {
        if (!types.includes(e.type)) types.push(e.type);
      }),
    );
    return types;
  }, [readings.data]);

  const addReading = useMutation({
    mutationFn: (body: { entries: { type: string; intensity: number }[]; note?: string }) =>
      api<PainReading>(`/migraine-events/${id}/pain-readings`, { method: 'POST', body }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['pain-readings', id] });
      setAdding(false);
      setSelected([]);
      setIntensities({});
      setNote('');
      setError(null);
    },
    onError: () => setError("Couldn't save that update. Please try again."),
  });

  const deleteReading = useMutation({
    mutationFn: (readingId: string) =>
      api(`/migraine-events/${id}/pain-readings/${readingId}`, { method: 'DELETE' }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['pain-readings', id] }),
  });

  const markEnded = useMutation({
    mutationFn: () =>
      api<MigraineEvent>(`/migraine-events/${id}`, {
        method: 'PATCH',
        body: { endTime: new Date().toISOString() },
      }),
    onSuccess: (data) => {
      queryClient.setQueryData(['migraine-event', id], data);
      void queryClient.invalidateQueries({ queryKey: ['calendar'] });
    },
  });

  const toggleType = (key: string) => {
    if (selected.includes(key)) {
      setSelected(selected.filter((k) => k !== key));
    } else {
      setSelected([...selected, key]);
      setIntensities((prev) => ({ ...prev, [key]: prev[key] ?? 5 }));
    }
  };

  const save = () => {
    setError(null);
    const entries = selected.map((type) => ({ type, intensity: intensities[type] ?? 5 }));
    addReading.mutate({ entries, note: note.trim() || undefined });
  };

  const ev = event.data;
  const list = readings.data ?? [];

  return (
    <ScrollView style={styles.container} contentContainerStyle={{ padding: spacing.lg, paddingBottom: spacing.xl }}>
      {ev && (
        <Card style={{ marginBottom: spacing.md }}>
          <Text style={typography.heading}>
            {new Date(ev.startTime).toLocaleDateString(undefined, {
              weekday: 'long',
              month: 'long',
              day: 'numeric',
            })}
          </Text>
          <Text style={[typography.secondary, { marginTop: 2 }]}>
            Started {new Date(ev.startTime).toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' })}
            {ev.endTime
              ? ` · ended ${new Date(ev.endTime).toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' })}`
              : ' · ongoing'}{' '}
            · {formatDuration(ev.startTime, ev.endTime)}
          </Text>
          <Text style={[typography.body, { marginTop: spacing.sm }]}>
            Overall severity: {ev.severity}/10 ({severityWord(ev.severity)})
          </Text>
          {!ev.endTime && (
            <Button
              title="Mark attack ended"
              variant="secondary"
              onPress={() => markEnded.mutate()}
              loading={markEnded.isPending}
              style={{ marginTop: spacing.md }}
            />
          )}
        </Card>
      )}

      <Card style={{ marginBottom: spacing.md }}>
        <SectionTitle>Pain over time</SectionTitle>
        <Text style={[typography.secondary, { marginBottom: spacing.md }]}>
          Log how each type of pain feels right now. Add updates through the attack to see how it changes.
        </Text>

        {list.length > 0 ? (
          <PainTimelineChart readings={list} allTypes={allTypes} />
        ) : (
          <Text style={[typography.caption, { marginBottom: spacing.sm }]}>
            No pain updates yet. Add your first one below.
          </Text>
        )}

        {!adding && (
          <Button
            title="Add pain update"
            onPress={() => setAdding(true)}
            style={{ marginTop: spacing.md }}
          />
        )}

        {adding && (
          <View style={{ marginTop: spacing.md, gap: spacing.md }}>
            <View>
              <Text style={[typography.body, { marginBottom: spacing.sm }]}>What are you feeling right now?</Text>
              <ChipGroup options={PAIN_TYPE_OPTIONS} selected={selected} onToggle={toggleType} />
            </View>

            {selected.map((type) => (
              <View key={type}>
                <Text style={[typography.secondary, { marginBottom: spacing.xs }]}>
                  {PAIN_TYPE_LABELS[type] ?? type} — intensity
                </Text>
                <IntensityScale
                  value={intensities[type] ?? 5}
                  onChange={(n) => setIntensities((prev) => ({ ...prev, [type]: n }))}
                />
              </View>
            ))}

            <View>
              <Text style={[typography.secondary, { marginBottom: spacing.xs }]}>Note (optional)</Text>
              <TextInput
                style={styles.note}
                placeholder="e.g. right temple, worse when I stand up"
                placeholderTextColor={colors.textMuted}
                value={note}
                onChangeText={setNote}
              />
            </View>

            {error && <Text style={{ color: colors.danger }}>{error}</Text>}

            <View style={{ flexDirection: 'row', gap: spacing.sm }}>
              <Button
                title="Save update"
                onPress={save}
                loading={addReading.isPending}
                disabled={selected.length === 0}
                style={{ flex: 1 }}
              />
              <Button
                title="Cancel"
                variant="ghost"
                onPress={() => {
                  setAdding(false);
                  setError(null);
                }}
                style={{ flex: 0.5 }}
              />
            </View>
          </View>
        )}
      </Card>

      {list.length > 0 && (
        <Card>
          <SectionTitle>Updates</SectionTitle>
          {[...list].reverse().map((r) => (
            <View key={r.id} style={styles.readingRow}>
              <View style={{ flex: 1 }}>
                <Text style={typography.secondary}>
                  {new Date(r.recordedAt).toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' })}
                </Text>
                <View style={styles.pillRow}>
                  {r.entries.map((e) => (
                    <View key={e.type} style={styles.pill}>
                      <Text style={styles.pillText}>
                        {PAIN_TYPE_LABELS[e.type] ?? e.type} {e.intensity}
                      </Text>
                    </View>
                  ))}
                </View>
                {r.note ? <Text style={[typography.caption, { marginTop: 4 }]}>{r.note}</Text> : null}
              </View>
              <Pressable
                accessibilityRole="button"
                accessibilityLabel="Delete this update"
                hitSlop={10}
                onPress={() => deleteReading.mutate(r.id)}>
                <Text style={styles.delete}>✕</Text>
              </Pressable>
            </View>
          ))}
        </Card>
      )}

      {event.isError && (
        <EmptyState title="Couldn't load this migraine" body="Go back and try opening it again." />
      )}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  scaleRow: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 5,
  },
  scaleDot: {
    width: 30,
    height: 30,
    borderRadius: radii.sm,
    backgroundColor: colors.surface,
    borderWidth: 1,
    borderColor: colors.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
  scaleDotActive: {
    backgroundColor: colors.accentDim,
    borderColor: colors.accent,
  },
  scaleText: {
    color: colors.textSecondary,
    fontSize: 13,
  },
  scaleTextActive: {
    color: colors.textPrimary,
    fontWeight: '700',
  },
  note: {
    backgroundColor: colors.surfaceRaised,
    borderRadius: radii.sm,
    borderWidth: 1,
    borderColor: colors.border,
    color: colors.textPrimary,
    fontSize: 16,
    padding: spacing.md,
  },
  readingRow: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: spacing.sm,
    paddingVertical: spacing.sm,
    borderTopWidth: 1,
    borderTopColor: colors.border,
  },
  pillRow: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 6,
    marginTop: 6,
  },
  pill: {
    backgroundColor: colors.surfaceRaised,
    borderRadius: radii.full,
    paddingHorizontal: 10,
    paddingVertical: 5,
    borderWidth: 1,
    borderColor: colors.border,
  },
  pillText: {
    color: colors.textSecondary,
    fontSize: 13,
  },
  delete: {
    color: colors.textMuted,
    fontSize: 16,
    paddingHorizontal: 4,
  },
});
