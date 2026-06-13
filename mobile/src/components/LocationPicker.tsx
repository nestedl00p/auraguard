import * as Location from 'expo-location';
import React, { useEffect, useRef, useState } from 'react';
import { ActivityIndicator, Platform, Pressable, StyleSheet, Text, TextInput, View } from 'react-native';
import { Button } from '@/components/ui';
import { colors, radii, spacing, typography } from '@/lib/theme';

const DEBOUNCE_MS = 300;
const MIN_QUERY_LENGTH = 2;

export interface PickedLocation {
  lat: number;
  lon: number;
  label: string;
}

interface GeocodeResult {
  name: string;
  admin1?: string;
  country?: string;
  latitude: number;
  longitude: number;
}

/**
 * Lets the user set a home location two ways:
 *  1. Device GPS (expo-location) — primary on real devices.
 *  2. City search via Open-Meteo's free, key-less geocoding API — a reliable
 *     fallback that works on web, emulators, and when GPS permission is denied.
 */
export function LocationPicker({
  value,
  onPicked,
}: {
  value: PickedLocation | null;
  onPicked: (location: PickedLocation) => void | Promise<void>;
}) {
  const [status, setStatus] = useState<string | null>(null);
  const [query, setQuery] = useState('');
  const [results, setResults] = useState<GeocodeResult[]>([]);
  const [searching, setSearching] = useState(false);
  const [gpsBusy, setGpsBusy] = useState(false);

  // Monotonic id so only the most recent in-flight request can update results.
  const latestRequest = useRef(0);
  // Set when a result is tapped, to suppress the debounced search that the
  // resulting query change would otherwise trigger.
  const skipNextSearch = useRef(false);

  const useGps = async () => {
    setStatus(null);
    setGpsBusy(true);
    try {
      const { status: perm } = await Location.requestForegroundPermissionsAsync();
      if (perm !== 'granted') {
        setStatus('Location permission was not granted. Try searching for your city below instead.');
        return;
      }
      const position = await Location.getCurrentPositionAsync({ accuracy: Location.Accuracy.Balanced });
      await onPicked({
        lat: position.coords.latitude,
        lon: position.coords.longitude,
        label: 'Current location',
      });
      setStatus('Location saved from GPS.');
    } catch {
      setStatus(
        Platform.OS === 'web'
          ? 'Your browser blocked location access. Search for your city below instead.'
          : 'Could not get your GPS location. Search for your city below instead.',
      );
    } finally {
      setGpsBusy(false);
    }
  };

  // Live autocomplete: re-search (debounced) whenever the query changes.
  // All state updates happen inside the timeout (asynchronously) rather than
  // synchronously in the effect body, to avoid cascading re-renders.
  useEffect(() => {
    if (skipNextSearch.current) {
      skipNextSearch.current = false;
      return;
    }

    const term = query.trim();
    const requestId = ++latestRequest.current;

    const handle = setTimeout(async () => {
      if (term.length < MIN_QUERY_LENGTH) {
        if (requestId !== latestRequest.current) return;
        setResults([]);
        setSearching(false);
        setStatus(null);
        return;
      }

      setSearching(true);
      setStatus(null);
      try {
        const url =
          'https://geocoding-api.open-meteo.com/v1/search' +
          `?name=${encodeURIComponent(term)}&count=8&language=en&format=json`;
        const response = await fetch(url);
        const data = (await response.json()) as { results?: GeocodeResult[] };
        // Ignore responses for queries the user has already typed past.
        if (requestId !== latestRequest.current) return;
        setResults(data.results ?? []);
        setStatus(!data.results || data.results.length === 0 ? 'No matching places found.' : null);
      } catch {
        if (requestId !== latestRequest.current) return;
        setStatus('Could not search right now. Check your connection and try again.');
      } finally {
        if (requestId === latestRequest.current) setSearching(false);
      }
    }, DEBOUNCE_MS);

    return () => clearTimeout(handle);
  }, [query]);

  const select = async (result: GeocodeResult) => {
    const label = [result.name, result.admin1, result.country].filter(Boolean).join(', ');
    // Stop any in-flight request and skip the search the query reset would trigger.
    latestRequest.current++;
    skipNextSearch.current = true;
    setResults([]);
    setSearching(false);
    setQuery('');
    await onPicked({ lat: result.latitude, lon: result.longitude, label });
    setStatus(`Location set to ${label}.`);
  };

  return (
    <View style={{ gap: spacing.md }}>
      <Button
        title={value ? 'Update with my GPS location' : 'Use my current location'}
        variant={value ? 'secondary' : 'primary'}
        loading={gpsBusy}
        onPress={useGps}
      />

      <View>
        <Text style={[typography.secondary, { marginBottom: spacing.sm }]}>Or search for your city</Text>
        <View style={styles.inputWrap}>
          <TextInput
            style={styles.input}
            placeholder="Start typing a city…"
            placeholderTextColor={colors.textMuted}
            value={query}
            onChangeText={setQuery}
            returnKeyType="search"
            autoCorrect={false}
          />
          {searching && <ActivityIndicator color={colors.accent} style={styles.inputSpinner} />}
        </View>
      </View>

      {results.length > 0 && (
        <View style={styles.results}>
          {results.map((result, i) => {
            const label = [result.name, result.admin1, result.country].filter(Boolean).join(', ');
            return (
              <Pressable
                key={`${result.latitude},${result.longitude},${i}`}
                style={[styles.resultRow, i < results.length - 1 && styles.resultDivider]}
                onPress={() => select(result)}>
                <Text style={typography.body}>{label}</Text>
              </Pressable>
            );
          })}
        </View>
      )}

      {value && (
        <Text style={[typography.secondary, { color: colors.accent }]}>
          Selected: {value.label} ({value.lat.toFixed(2)}, {value.lon.toFixed(2)})
        </Text>
      )}

      {status && <Text style={typography.caption}>{status}</Text>}
    </View>
  );
}

const styles = StyleSheet.create({
  inputWrap: {
    justifyContent: 'center',
  },
  input: {
    backgroundColor: colors.surfaceRaised,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: radii.sm,
    color: colors.textPrimary,
    fontSize: 16,
    paddingHorizontal: spacing.md,
    paddingVertical: 12,
    paddingRight: 44,
  },
  inputSpinner: {
    position: 'absolute',
    right: spacing.md,
  },
  results: {
    backgroundColor: colors.surface,
    borderRadius: radii.sm,
    borderWidth: 1,
    borderColor: colors.border,
  },
  resultRow: {
    paddingVertical: 14,
    paddingHorizontal: spacing.md,
  },
  resultDivider: {
    borderBottomWidth: 1,
    borderBottomColor: colors.border,
  },
});
