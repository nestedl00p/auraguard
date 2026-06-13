import { useQuery } from '@tanstack/react-query';
import React from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { Card, EmptyState, SectionTitle } from '@/components/ui';
import { api } from '@/lib/api';
import { colors, spacing, typography } from '@/lib/theme';
import type { InsightsSummary } from '@/lib/types';

export default function Insights() {
  const query = useQuery({
    queryKey: ['insights', 'summary'],
    queryFn: () => api<InsightsSummary>('/insights/summary'),
  });

  const data = query.data;

  return (
    <ScrollView style={styles.container} contentContainerStyle={{ padding: spacing.lg, paddingBottom: spacing.xl }}>
      {data && (
        <View style={styles.statsRow}>
          <Card style={styles.stat}>
            <Text style={styles.statValue}>{data.eventCount}</Text>
            <Text style={typography.caption}>migraines (90 days)</Text>
          </Card>
          <Card style={styles.stat}>
            <Text style={styles.statValue}>{data.averageSeverity ?? '—'}</Text>
            <Text style={typography.caption}>avg. severity</Text>
          </Card>
        </View>
      )}

      {data?.cards.map((card) => (
        <Card key={card.id} style={{ marginBottom: spacing.md }}>
          <SectionTitle>{card.title}</SectionTitle>
          <Text style={typography.body}>{card.body}</Text>
        </Card>
      ))}

      {data && data.cards.length === 0 && (
        <EmptyState
          title="Patterns appear here"
          body="Log a few migraines and insights will appear here. Most patterns show up after 5-10 entries."
        />
      )}

      <Text style={[typography.caption, { marginTop: spacing.md, lineHeight: 18 }]}>
        Migraine risk is personal. These patterns describe your own history — they are observations, not
        predictions or medical advice.
      </Text>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  statsRow: {
    flexDirection: 'row',
    gap: spacing.sm,
    marginBottom: spacing.md,
  },
  stat: {
    flex: 1,
    alignItems: 'center',
  },
  statValue: {
    fontSize: 30,
    fontWeight: '700',
    color: colors.textPrimary,
  },
});
