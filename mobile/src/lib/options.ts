/** Shared option lists used by onboarding and the migraine log form. */

export const TRIGGER_OPTIONS = [
  { key: 'pressure', label: 'Pressure changes' },
  { key: 'humidity', label: 'Humidity' },
  { key: 'temperature', label: 'Temperature swings' },
  { key: 'storms', label: 'Storms' },
  { key: 'wind', label: 'Wind' },
  { key: 'pollen', label: 'Pollen' },
  { key: 'air_quality', label: 'Air quality' },
  { key: 'sleep', label: 'Lack of sleep' },
  { key: 'stress', label: 'Stress' },
  { key: 'hormonal', label: 'Hormonal changes' },
  { key: 'food', label: 'Certain foods' },
  { key: 'bright_light', label: 'Bright light' },
  { key: 'screen_time', label: 'Screen time' },
] as const;

export const SYMPTOM_OPTIONS = [
  { key: 'head_pain', label: 'Head pain' },
  { key: 'aura', label: 'Aura' },
  { key: 'nausea', label: 'Nausea' },
  { key: 'light_sensitivity', label: 'Light sensitivity' },
  { key: 'sound_sensitivity', label: 'Sound sensitivity' },
  { key: 'dizziness', label: 'Dizziness' },
  { key: 'neck_pain', label: 'Neck pain' },
  { key: 'fatigue', label: 'Fatigue' },
  { key: 'brain_fog', label: 'Brain fog' },
] as const;

export const FREQUENCY_OPTIONS = [
  { key: 'Rarely', label: 'A few times a year' },
  { key: 'Monthly', label: 'About once a month' },
  { key: 'Weekly', label: 'About once a week' },
  { key: 'SeveralPerWeek', label: 'Several times a week' },
  { key: 'Daily', label: 'Almost daily' },
] as const;

/** Pain qualities a user can experience, often several at once during one attack. */
export const PAIN_TYPE_OPTIONS = [
  { key: 'throbbing', label: 'Throbbing' },
  { key: 'pounding', label: 'Pounding' },
  { key: 'pulsating', label: 'Pulsating' },
  { key: 'pressure', label: 'Pressure / squeezing' },
  { key: 'stabbing', label: 'Stabbing' },
  { key: 'ice_pick', label: 'Ice pick' },
  { key: 'burning', label: 'Burning' },
  { key: 'sharp', label: 'Sharp' },
  { key: 'dull_ache', label: 'Dull ache' },
  { key: 'tight_band', label: 'Tight band' },
] as const;

export const PAIN_TYPE_LABELS: Record<string, string> = Object.fromEntries(
  PAIN_TYPE_OPTIONS.map((o) => [o.key, o.label]),
);

export const PAIN_LOCATION_OPTIONS = [
  { key: 'LeftSide', label: 'Left side' },
  { key: 'RightSide', label: 'Right side' },
  { key: 'BothSides', label: 'Both sides' },
  { key: 'Forehead', label: 'Forehead' },
  { key: 'BackOfHead', label: 'Back of head' },
  { key: 'BehindEyes', label: 'Behind eyes' },
  { key: 'Neck', label: 'Neck' },
] as const;

export const MEDICATION_OPTIONS = [
  'Ibuprofen',
  'Acetaminophen',
  'Aspirin',
  'Naproxen',
  'Triptan',
  'Prescription medication',
  'Other',
];

export const RELIEF_OPTIONS = [
  'Dark room',
  'Sleep',
  'Cold compress',
  'Hydration',
  'Caffeine',
  'Quiet space',
  'Massage',
];

export const IMPACT_OPTIONS = [
  { key: 'work', label: 'Work' },
  { key: 'sleep', label: 'Sleep' },
  { key: 'social', label: 'Social plans' },
  { key: 'daily', label: 'Daily tasks' },
] as const;

export const PREP_CHECKLIST = [
  'Drink water regularly',
  'Eat a balanced meal',
  'Reduce screen brightness',
  'Keep your medication nearby',
  'Avoid overbooking today',
  'Prioritize sleep tonight',
  'Prepare a quiet space',
  'Note any early symptoms',
];
