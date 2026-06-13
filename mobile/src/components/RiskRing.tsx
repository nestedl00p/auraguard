import React from 'react';
import { Text, View } from 'react-native';
import Svg, { Circle } from 'react-native-svg';
import { colors, riskLabels, type RiskLevel } from '@/lib/theme';

/**
 * The home-screen hero: a large ring filled proportionally to the 0-100 risk
 * score, tinted with the (deliberately desaturated) level color.
 */
export function RiskRing({ score, level, size = 200 }: { score: number; level: RiskLevel; size?: number }) {
  const strokeWidth = 14;
  const radius = (size - strokeWidth) / 2;
  const circumference = 2 * Math.PI * radius;
  const progress = Math.min(100, Math.max(0, score)) / 100;
  const color = colors.risk[level];

  return (
    <View
      style={{ width: size, height: size, alignItems: 'center', justifyContent: 'center' }}
      accessible
      accessibilityLabel={`Today's migraine risk: ${riskLabels[level]}, ${score} out of 100`}>
      <Svg width={size} height={size} style={{ position: 'absolute', transform: [{ rotate: '-90deg' }] }}>
        <Circle
          cx={size / 2}
          cy={size / 2}
          r={radius}
          stroke={colors.surfaceRaised}
          strokeWidth={strokeWidth}
          fill="none"
        />
        <Circle
          cx={size / 2}
          cy={size / 2}
          r={radius}
          stroke={color}
          strokeWidth={strokeWidth}
          fill="none"
          strokeLinecap="round"
          strokeDasharray={circumference}
          strokeDashoffset={circumference * (1 - progress)}
        />
      </Svg>
      <Text style={{ fontSize: 52, fontWeight: '700', color: colors.textPrimary }}>{score}</Text>
      <Text style={{ fontSize: 17, fontWeight: '600', color }}>{riskLabels[level]}</Text>
      <Text style={{ fontSize: 12, color: colors.textMuted, marginTop: 2 }}>of 100</Text>
    </View>
  );
}
