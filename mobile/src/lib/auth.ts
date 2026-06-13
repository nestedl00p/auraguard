import * as SecureStore from 'expo-secure-store';
import { Platform } from 'react-native';
import { create } from 'zustand';
import type { AuthResponse, UserDto } from './types';

const ACCESS_KEY = 'auraguard.accessToken';
const REFRESH_KEY = 'auraguard.refreshToken';
const USER_KEY = 'auraguard.user';

// SecureStore is unavailable on web; fall back to localStorage for dev builds.
const storage = {
  async get(key: string): Promise<string | null> {
    if (Platform.OS === 'web') return globalThis.localStorage?.getItem(key) ?? null;
    return SecureStore.getItemAsync(key);
  },
  async set(key: string, value: string): Promise<void> {
    if (Platform.OS === 'web') {
      globalThis.localStorage?.setItem(key, value);
      return;
    }
    await SecureStore.setItemAsync(key, value);
  },
  async remove(key: string): Promise<void> {
    if (Platform.OS === 'web') {
      globalThis.localStorage?.removeItem(key);
      return;
    }
    await SecureStore.deleteItemAsync(key);
  },
};

interface AuthState {
  hydrated: boolean;
  accessToken: string | null;
  refreshToken: string | null;
  user: UserDto | null;
  hydrate: () => Promise<void>;
  setSession: (auth: AuthResponse) => Promise<void>;
  setUser: (user: UserDto) => void;
  signOut: () => Promise<void>;
}

export const useAuth = create<AuthState>((set) => ({
  hydrated: false,
  accessToken: null,
  refreshToken: null,
  user: null,

  hydrate: async () => {
    const [accessToken, refreshToken, userJson] = await Promise.all([
      storage.get(ACCESS_KEY),
      storage.get(REFRESH_KEY),
      storage.get(USER_KEY),
    ]);
    set({
      hydrated: true,
      accessToken,
      refreshToken,
      user: userJson ? (JSON.parse(userJson) as UserDto) : null,
    });
  },

  setSession: async (auth) => {
    await Promise.all([
      storage.set(ACCESS_KEY, auth.accessToken),
      storage.set(REFRESH_KEY, auth.refreshToken),
      storage.set(USER_KEY, JSON.stringify(auth.user)),
    ]);
    set({ accessToken: auth.accessToken, refreshToken: auth.refreshToken, user: auth.user });
  },

  setUser: (user) => {
    set({ user });
    void storage.set(USER_KEY, JSON.stringify(user));
  },

  signOut: async () => {
    await Promise.all([storage.remove(ACCESS_KEY), storage.remove(REFRESH_KEY), storage.remove(USER_KEY)]);
    set({ accessToken: null, refreshToken: null, user: null });
  },
}));
