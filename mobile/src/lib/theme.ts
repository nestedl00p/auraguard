/**
 * AuraGuard design tokens. Dark-first, calm, low-stimulus palette:
 * deep blue-night backgrounds, soft teal accent, and desaturated risk
 * colors (never alarm-red) so the app stays comfortable mid-attack.
 */
export const colors = {
  background: '#0C1220',
  surface: '#151E32',
  surfaceRaised: '#1C2740',
  border: '#26334F',

  textPrimary: '#E8EDF7',
  textSecondary: '#9AA7BD',
  textMuted: '#67748C',

  accent: '#5ED3C8',
  accentDim: '#2E6B66',

  risk: {
    Low: '#7FC8A9',
    Moderate: '#E5C07B',
    High: '#E08A6E',
    VeryHigh: '#C26478',
  },

  danger: '#C26478',
} as const;

export type RiskLevel = keyof typeof colors.risk;

export const riskLabels: Record<RiskLevel, string> = {
  Low: 'Low',
  Moderate: 'Moderate',
  High: 'High',
  VeryHigh: 'Very High',
};

export const spacing = {
  xs: 4,
  sm: 8,
  md: 16,
  lg: 24,
  xl: 32,
} as const;

export const radii = {
  sm: 10,
  md: 16,
  lg: 24,
  full: 999,
} as const;

export const typography = {
  // Generous sizes by default; the app must stay readable for someone in pain.
  title: { fontSize: 28, fontWeight: '700' as const, color: colors.textPrimary },
  heading: { fontSize: 20, fontWeight: '600' as const, color: colors.textPrimary },
  body: { fontSize: 16, color: colors.textPrimary, lineHeight: 23 },
  secondary: { fontSize: 15, color: colors.textSecondary, lineHeight: 21 },
  caption: { fontSize: 13, color: colors.textMuted },
};
