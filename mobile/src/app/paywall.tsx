import { useRouter } from 'expo-router';
import React from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { Button, Card } from '@/components/ui';
import { colors, radii, spacing, typography } from '@/lib/theme';

const FEATURES = [
  ['72-hour risk forecast', 'See three days ahead instead of one.'],
  ['Personalized trigger insights', 'Which conditions matter most for you.'],
  ['Custom alert thresholds', 'Tune when and how often you hear from us.'],
  ['Medication & relief tracking', 'Spot what actually helps over time.'],
  ['Weekly migraine report', 'A calm summary of your patterns.'],
  ['Full history & data export', 'Your complete record, always yours.'],
];

const PLANS = [
  { key: 'monthly', price: '$4.99', period: '/month', note: null },
  { key: 'yearly', price: '$39.99', period: '/year', note: 'Save 33%' },
  { key: 'lifetime', price: '$99', period: ' once', note: 'Launch deal' },
];

export default function Paywall() {
  const router = useRouter();

  return (
    <ScrollView style={styles.container} contentContainerStyle={{ padding: spacing.lg, paddingBottom: spacing.xl }}>
      <Text style={typography.title}>See further ahead.{'\n'}Understand more.</Text>
      <Text style={[typography.secondary, { marginTop: spacing.sm, marginBottom: spacing.lg }]}>
        Every new account starts with a free 7-day Premium trial. Your patterns are personal — Premium gives
        you the full picture, and supports an app that never sells your health data.
      </Text>

      <Card style={{ marginBottom: spacing.lg }}>
        {FEATURES.map(([title, body]) => (
          <View key={title} style={styles.feature}>
            <Text style={{ color: colors.accent, fontSize: 16 }}>✓</Text>
            <View style={{ flex: 1 }}>
              <Text style={typography.body}>{title}</Text>
              <Text style={typography.caption}>{body}</Text>
            </View>
          </View>
        ))}
      </Card>

      <View style={styles.plans}>
        {PLANS.map((plan) => (
          <View key={plan.key} style={[styles.plan, plan.key === 'yearly' && styles.planHighlight]}>
            {plan.note && <Text style={styles.planNote}>{plan.note}</Text>}
            <Text style={styles.planPrice}>{plan.price}</Text>
            <Text style={typography.caption}>{plan.period}</Text>
          </View>
        ))}
      </View>

      <Button
        title="Continue"
        onPress={() => {
          // In-app purchases arrive in Phase 3 (RevenueCat / StoreKit / Play Billing).
          router.back();
        }}
        style={{ marginTop: spacing.lg }}
      />
      <Button title="Not now" variant="ghost" onPress={() => router.back()} />

      <Text style={[typography.caption, { textAlign: 'center', marginTop: spacing.sm, lineHeight: 18 }]}>
        Purchases are coming soon. Everything you track on the free plan stays yours either way.
      </Text>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  feature: {
    flexDirection: 'row',
    gap: spacing.sm,
    paddingVertical: 9,
    alignItems: 'flex-start',
  },
  plans: {
    flexDirection: 'row',
    gap: spacing.sm,
  },
  plan: {
    flex: 1,
    alignItems: 'center',
    paddingVertical: spacing.md,
    borderRadius: radii.md,
    borderWidth: 1,
    borderColor: colors.border,
    backgroundColor: colors.surface,
  },
  planHighlight: {
    borderColor: colors.accent,
    backgroundColor: 'rgba(94, 211, 200, 0.07)',
  },
  planNote: {
    color: colors.accent,
    fontSize: 11,
    fontWeight: '700',
    marginBottom: 4,
    textTransform: 'uppercase',
  },
  planPrice: {
    fontSize: 22,
    fontWeight: '700',
    color: colors.textPrimary,
  },
});
