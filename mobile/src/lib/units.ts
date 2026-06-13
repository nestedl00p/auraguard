import type { SettingsDto } from './types';

export type UnitSystem = 'Metric' | 'Imperial';

/** Converts a Celsius value to the user's preferred unit and returns value + label. */
export function formatTemperatureValues(celsius: number[], units: UnitSystem | undefined) {
  const imperial = units === 'Imperial';
  return {
    values: imperial ? celsius.map((c) => c * 1.8 + 32) : celsius,
    unit: imperial ? '\u00B0F' : '\u00B0C',
  };
}

export function preferredUnits(settings: SettingsDto | undefined): UnitSystem {
  return settings?.preferredUnits === 'Metric' ? 'Metric' : 'Imperial';
}
