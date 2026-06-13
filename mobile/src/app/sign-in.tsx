import { useLocalSearchParams, useRouter } from 'expo-router';
import React, { useState } from 'react';
import {
  KeyboardAvoidingView,
  Platform,
  StyleSheet,
  Text,
  TextInput,
} from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { Button } from '@/components/ui';
import { api, ApiError } from '@/lib/api';
import { useAuth } from '@/lib/auth';
import { colors, radii, spacing, typography } from '@/lib/theme';
import type { AuthResponse } from '@/lib/types';

export default function SignIn() {
  const router = useRouter();
  const params = useLocalSearchParams<{ mode?: string }>();
  const [mode, setMode] = useState<'login' | 'register'>(params.mode === 'register' ? 'register' : 'login');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const setSession = useAuth((s) => s.setSession);

  const submit = async () => {
    setError(null);
    if (!email.includes('@') || password.length < 8) {
      setError('Enter a valid email and a password with at least 8 characters.');
      return;
    }
    setBusy(true);
    try {
      const timezone = Intl.DateTimeFormat().resolvedOptions().timeZone;
      const auth = await api<AuthResponse>(`/auth/${mode}`, {
        method: 'POST',
        body: mode === 'register' ? { email, password, timezone } : { email, password },
      });
      await setSession(auth);
      router.replace(auth.user.onboardingCompleted ? '/(tabs)' : '/onboarding');
    } catch (e) {
      setError(e instanceof ApiError ? e.message : 'Something went wrong. Please try again.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <SafeAreaView style={styles.container}>
      <KeyboardAvoidingView
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
        style={styles.content}>
        <Text style={typography.title}>
          {mode === 'register' ? 'Create your account' : 'Welcome back'}
        </Text>
        <Text style={[typography.secondary, { marginTop: spacing.sm, marginBottom: spacing.lg }]}>
          {mode === 'register'
            ? 'Your data stays private and is only used to build your personal forecast.'
            : 'Sign in to see your migraine risk forecast.'}
        </Text>

        <TextInput
          style={styles.input}
          placeholder="Email"
          placeholderTextColor={colors.textMuted}
          autoCapitalize="none"
          keyboardType="email-address"
          autoComplete="email"
          value={email}
          onChangeText={setEmail}
        />
        <TextInput
          style={styles.input}
          placeholder="Password"
          placeholderTextColor={colors.textMuted}
          secureTextEntry
          autoComplete={mode === 'register' ? 'new-password' : 'current-password'}
          value={password}
          onChangeText={setPassword}
        />

        {error && <Text style={styles.error}>{error}</Text>}

        <Button
          title={mode === 'register' ? 'Create account' : 'Sign in'}
          onPress={submit}
          loading={busy}
          style={{ marginTop: spacing.sm }}
        />
        <Button
          title={mode === 'register' ? 'I already have an account' : "I'm new — create an account"}
          variant="ghost"
          onPress={() => {
            setMode(mode === 'register' ? 'login' : 'register');
            setError(null);
          }}
        />
      </KeyboardAvoidingView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
  },
  content: {
    flex: 1,
    padding: spacing.lg,
    justifyContent: 'center',
  },
  input: {
    backgroundColor: colors.surface,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: radii.sm,
    color: colors.textPrimary,
    fontSize: 16,
    paddingHorizontal: spacing.md,
    paddingVertical: 14,
    marginBottom: spacing.sm,
  },
  error: {
    color: colors.danger,
    fontSize: 14,
    marginBottom: spacing.sm,
  },
});
