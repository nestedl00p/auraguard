import * as Device from 'expo-device';
import * as Notifications from 'expo-notifications';
import { Platform } from 'react-native';
import { api } from './api';

/**
 * Asks for notification permission and registers the Expo push token with the
 * backend. Returns true when alerts are fully set up. Safe to call repeatedly.
 */
export async function registerForPushNotifications(): Promise<boolean> {
  if (Platform.OS === 'web' || !Device.isDevice) return false;

  const { status: existing } = await Notifications.getPermissionsAsync();
  let status = existing;
  if (existing !== 'granted') {
    ({ status } = await Notifications.requestPermissionsAsync());
  }
  if (status !== 'granted') return false;

  if (Platform.OS === 'android') {
    await Notifications.setNotificationChannelAsync('risk-alerts', {
      name: 'Risk alerts',
      importance: Notifications.AndroidImportance.DEFAULT,
    });
  }

  try {
    const token = (await Notifications.getExpoPushTokenAsync()).data;
    await api('/devices/register', {
      method: 'POST',
      body: { expoPushToken: token, platform: Platform.OS === 'ios' ? 'Ios' : 'Android' },
    });
    return true;
  } catch {
    return false;
  }
}
