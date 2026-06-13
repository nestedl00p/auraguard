import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useRouter } from 'expo-router';
import React from 'react';
import { Alert, Linking, Pressable, ScrollView, StyleSheet, Switch, Text, View } from 'react-native';
import { LocationPicker, type PickedLocation } from '@/components/LocationPicker';
import { Button, Card, SectionTitle } from '@/components/ui';
import { API_URL, api } from '@/lib/api';
import { useAuth } from '@/lib/auth';
import { colors, spacing, typography } from '@/lib/theme';
import type { SettingsDto, SubscriptionInfo } from '@/lib/types';

function trialDaysLeft(trialEndsAt: string | null): number {
  if (!trialEndsAt) return 0;
  const ms = new Date(trialEndsAt).getTime() - Date.now();
  return Math.max(0, Math.ceil(ms / 86_400_000));
}

export default function Profile() {
  const router = useRouter();
  const queryClient = useQueryClient();
  const { user, accessToken, signOut } = useAuth();

  const settings = useQuery({
    queryKey: ['settings'],
    queryFn: () => api<SettingsDto>('/settings'),
  });

  const subscription = useQuery({
    queryKey: ['subscription'],
    queryFn: () => api<SubscriptionInfo>('/subscription'),
  });

  const updateSettings = useMutation({
    mutationFn: (body: Partial<SettingsDto>) => api<SettingsDto>('/settings', { method: 'PUT', body }),
    onSuccess: (data) => queryClient.setQueryData(['settings'], data),
  });

  const updateLocation = async (picked: PickedLocation) => {
    await updateSettings.mutateAsync({
      homeLatitude: picked.lat,
      homeLongitude: picked.lon,
      homeLabel: picked.label,
    });
    await queryClient.invalidateQueries({ queryKey: ['risk'] });
    await queryClient.invalidateQueries({ queryKey: ['weather'] });
  };

  const exportData = () => {
    // The export endpoint returns a JSON file; open it with the auth token attached
    // via a one-time browser request. For MVP simplicity we surface the URL.
    Alert.alert(
      'Export your data',
      'Your full data export (account, migraines, weather snapshots, risk scores) is available as JSON from the API.',
      [
        { text: 'Cancel', style: 'cancel' },
        {
          text: 'Open export',
          onPress: () => void Linking.openURL(`${API_URL}/me/export?access_token=${accessToken}`),
        },
      ],
    );
  };

  const deleteAccount = () => {
    Alert.alert(
      'Delete your account?',
      'Your account will be deactivated immediately and all data permanently deleted after 30 days. This cannot be undone.',
      [
        { text: 'Cancel', style: 'cancel' },
        {
          text: 'Delete account',
          style: 'destructive',
          onPress: async () => {
            await api('/me', { method: 'DELETE' });
            await signOut();
            router.replace('/welcome');
          },
        },
      ],
    );
  };

  const s = settings.data;
  const sub = subscription.data;

  return (
    <ScrollView style={styles.container} contentContainerStyle={{ padding: spacing.lg, paddingBottom: spacing.xl }}>
      <Card style={{ marginBottom: spacing.md }}>
        <SectionTitle>Account</SectionTitle>
        <Text style={typography.body}>{user?.email}</Text>
        <Text style={[typography.secondary, { marginTop: 2 }]}>
          {sub?.isTrial
            ? `Premium trial — ${trialDaysLeft(sub.trialEndsAt)} day${trialDaysLeft(sub.trialEndsAt) === 1 ? '' : 's'} left`
            : user?.isPremium
              ? 'AuraGuard Premium'
              : 'Free plan'}
        </Text>
        {sub?.isTrial && (
          <Text style={[typography.caption, { marginTop: spacing.xs }]}>
            You have full access to every Premium feature during your trial.
          </Text>
        )}
        {!user?.isPremium && (
          <Button
            title="Upgrade to Premium"
            variant="secondary"
            onPress={() => router.push('/paywall')}
            style={{ marginTop: spacing.md }}
          />
        )}
        {sub?.isTrial && (
          <Button
            title="See Premium plans"
            variant="secondary"
            onPress={() => router.push('/paywall')}
            style={{ marginTop: spacing.md }}
          />
        )}
      </Card>

      <Card style={{ marginBottom: spacing.md }}>
        <SectionTitle>Location</SectionTitle>
        <Text style={[typography.secondary, { marginBottom: spacing.md }]}>
          {s?.homeLatitude != null
            ? `Home: ${s.homeLabel ?? `${s.homeLatitude.toFixed(2)}, ${s.homeLongitude?.toFixed(2)}`}`
            : 'No home location set yet.'}
        </Text>
        <LocationPicker
          value={
            s?.homeLatitude != null && s.homeLongitude != null
              ? { lat: s.homeLatitude, lon: s.homeLongitude, label: s.homeLabel ?? 'Home' }
              : null
          }
          onPicked={updateLocation}
        />
      </Card>

      <Card style={{ marginBottom: spacing.md }}>
        <SectionTitle>Preferences</SectionTitle>
        <View style={styles.row}>
          <Text style={typography.body}>Use Fahrenheit</Text>
          <Switch
            value={s?.preferredUnits === 'Imperial'}
            onValueChange={(value) =>
              updateSettings.mutate({ preferredUnits: value ? 'Imperial' : 'Metric' })
            }
            trackColor={{ true: colors.accentDim }}
            thumbColor={s?.preferredUnits === 'Imperial' ? colors.accent : colors.textMuted}
          />
        </View>
        <Pressable style={styles.row} onPress={() => router.push('/alerts-settings')}>
          <Text style={typography.body}>Alerts & notifications</Text>
          <Text style={{ color: colors.textMuted, fontSize: 18 }}>›</Text>
        </Pressable>
      </Card>

      <Card style={{ marginBottom: spacing.md }}>
        <SectionTitle>Privacy & data</SectionTitle>
        <Text style={[typography.secondary, { marginBottom: spacing.md }]}>
          Your health data belongs to you. Export it anytime, or delete your account and all associated
          data.
        </Text>
        <Button title="Export my data" variant="secondary" onPress={exportData} />
        <Button
          title="Delete my account"
          variant="danger"
          onPress={deleteAccount}
          style={{ marginTop: spacing.sm }}
        />
      </Card>

      <Button
        title="Sign out"
        variant="ghost"
        onPress={async () => {
          await signOut();
          router.replace('/welcome');
        }}
      />

      <Text style={[typography.caption, { textAlign: 'center', marginTop: spacing.md, lineHeight: 18 }]}>
        AuraGuard is a wellness and tracking tool. It does not provide medical advice, diagnosis, or
        treatment, and is not a substitute for care from a qualified health professional. If your
        headaches change suddenly or severely, seek medical attention.
      </Text>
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
    justifyContent: 'space-between',
    paddingVertical: 12,
  },
});
