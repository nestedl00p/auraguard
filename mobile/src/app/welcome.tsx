import { useRouter } from 'expo-router';
import React from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { Button } from '@/components/ui';
import { colors, spacing, typography } from '@/lib/theme';

export default function Welcome() {
  const router = useRouter();

  return (
    <SafeAreaView style={styles.container}>
      <View style={styles.hero}>
        <View style={styles.glow} />
        <Text style={styles.brand}>AuraGuard</Text>
        <Text style={styles.headline}>Your personal migraine weather forecast.</Text>
        <Text style={[typography.secondary, styles.subtitle]}>
          AuraGuard watches the weather patterns that may affect you — barometric pressure, humidity,
          storms, and more — so you can prepare, not just react.
        </Text>
      </View>

      <View style={styles.actions}>
        <Button title="Get Started" onPress={() => router.push('/sign-in?mode=register')} />
        <Button
          title="I already have an account"
          variant="ghost"
          onPress={() => router.push('/sign-in?mode=login')}
        />
        <Text style={styles.disclaimer}>
          AuraGuard is a wellness and tracking tool. It does not provide medical advice, diagnosis, or
          treatment.
        </Text>
      </View>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
    padding: spacing.lg,
  },
  hero: {
    flex: 1,
    justifyContent: 'center',
  },
  glow: {
    position: 'absolute',
    top: '18%',
    alignSelf: 'center',
    width: 260,
    height: 260,
    borderRadius: 130,
    backgroundColor: colors.accent,
    opacity: 0.07,
  },
  brand: {
    fontSize: 18,
    fontWeight: '700',
    color: colors.accent,
    letterSpacing: 2,
    textTransform: 'uppercase',
    marginBottom: spacing.md,
  },
  headline: {
    fontSize: 34,
    fontWeight: '700',
    color: colors.textPrimary,
    lineHeight: 42,
    marginBottom: spacing.md,
  },
  subtitle: {
    fontSize: 16,
    lineHeight: 24,
  },
  actions: {
    gap: spacing.sm,
  },
  disclaimer: {
    ...typography.caption,
    textAlign: 'center',
    marginTop: spacing.sm,
    lineHeight: 18,
  },
});
