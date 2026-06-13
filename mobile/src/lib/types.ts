export type RiskLevel = 'Low' | 'Moderate' | 'High' | 'VeryHigh';

export interface UserDto {
  id: string;
  email: string;
  timezone: string;
  createdAt: string;
  onboardingCompleted: boolean;
  isPremium: boolean;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  user: UserDto;
}

export interface SettingsDto {
  homeLatitude: number | null;
  homeLongitude: number | null;
  homeLabel: string | null;
  notificationsEnabled: boolean;
  notificationStartTime: string;
  notificationEndTime: string;
  preferredUnits: 'Metric' | 'Imperial';
  knownTriggers: string[];
  typicalSymptoms: string[];
  riskAlertThreshold: number;
  maxAlertsPerDay: number;
  migraineFrequency: string;
  suspectsWeatherTrigger: boolean;
  onboardingCompleted: boolean;
}

export type UpdateSettingsRequest = Partial<SettingsDto> & { timezone?: string };

export interface RiskFactor {
  factor: string;
  points: number;
  description: string;
}

export interface CurrentRisk {
  timestamp: string;
  score: number;
  level: RiskLevel;
  explanation: string;
  factors: RiskFactor[];
  modelVersion: string;
}

export interface HourlyRiskPoint {
  timestamp: string;
  score: number;
  level: RiskLevel;
}

export interface RiskSummary {
  current: CurrentRisk;
  todayPeakScore: number;
  todayPeakLevel: RiskLevel;
  todayPeakTime: string | null;
  headline: string;
}

export interface WeatherPoint {
  timestamp: string;
  pressureHpa: number;
  humidityPercent: number;
  temperatureC: number;
  windSpeedKmh: number;
  precipitationMmH: number;
  stormProbability: number;
  pollenIndex: number | null;
  airQualityIndex: number | null;
}

export interface WeatherSnapshotDto {
  timestamp: string;
  barometricPressure: number;
  pressureTrend6h: number | null;
  pressureTrend12h: number | null;
  humidity: number;
  temperature: number;
  windSpeed: number;
  stormProbability: number;
  pollenIndex: number | null;
  airQualityIndex: number | null;
}

export type PainLocation =
  | 'Unspecified'
  | 'LeftSide'
  | 'RightSide'
  | 'BothSides'
  | 'Forehead'
  | 'BackOfHead'
  | 'BehindEyes'
  | 'Neck';

export interface MigraineEvent {
  id: string;
  startTime: string;
  endTime: string | null;
  severity: number;
  painLocation: PainLocation;
  symptoms: string[];
  suspectedTriggers: string[];
  medications: string[];
  reliefMethods: string[];
  notes: string | null;
  impactFlags: string[];
  weather: WeatherSnapshotDto | null;
  createdAt: string;
}

export interface CreateMigraineEvent {
  startTime: string;
  endTime?: string | null;
  severity: number;
  painLocation?: PainLocation;
  symptoms?: string[];
  suspectedTriggers?: string[];
  medications?: string[];
  reliefMethods?: string[];
  notes?: string;
  impactFlags?: string[];
}

export interface PainEntry {
  type: string;
  intensity: number;
}

export interface PainReading {
  id: string;
  recordedAt: string;
  note: string | null;
  entries: PainEntry[];
  createdAt: string;
}

export interface CreatePainReading {
  recordedAt?: string;
  note?: string;
  entries: PainEntry[];
}

export interface CalendarDay {
  date: string;
  migraineCount: number;
  maxSeverity: number | null;
  medicationTaken: boolean;
  peakRiskScore: number | null;
}

export interface CalendarMonth {
  month: string;
  days: CalendarDay[];
  migraineFreeStreakDays: number;
}

export interface InsightCard {
  id: string;
  title: string;
  body: string;
}

export interface InsightsSummary {
  eventCount: number;
  eventsWithWeather: number;
  averageSeverity: number | null;
  cards: InsightCard[];
}

export interface SubscriptionInfo {
  plan: string;
  status: string;
  provider: string;
  renewsAt: string | null;
  isPremium: boolean;
  isTrial: boolean;
  trialEndsAt: string | null;
}
