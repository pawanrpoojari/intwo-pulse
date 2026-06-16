/**
 * Intwo Pulse brand tokens — single source of truth.
 * Derived from intwo.cloud / portal palette. No hardcoded colors in screens.
 */
export const tokens = {
  color: {
    background: "#FFFFFF",
    backgroundAlt: "#F5F7FA",
    textPrimary: "#1A1A2E",
    textSecondary: "#2D2D2D",
    textMuted: "#6B7280",
    accent: "#0078D4",
    accentHover: "#106EBE",
    accentLight: "#00A4EF",
    accentGradientStart: "#0078D4",
    accentGradientEnd: "#00A4EF",
    border: "#E5E7EB",
    cardShadow: "rgba(26, 26, 46, 0.08)",
    success: "#107C10",
    warning: "#CA5010",
    danger: "#D13438",
    white: "#FFFFFF",
    accentSurface: "#E8F4FD",
    accentMuted: "#0078D41A",
  },
  font: {
    headlineWeight: "700" as const,
    bodyWeight: "400" as const,
    labelWeight: "600" as const,
    sizeHeadline: 28,
    sizeTitle: 20,
    sizeBody: 16,
    sizeLabel: 12,
    lineHeightBody: 24,
  },
  radius: {
    sm: 6,
    md: 10,
    lg: 12,
    pill: 999,
  },
  spacing: {
    xs: 4,
    sm: 8,
    md: 16,
    lg: 24,
    xl: 32,
    xxl: 48,
  },
} as const;

export type IntwoTokens = typeof tokens;

export const intwoTheme = {
  colors: tokens.color,
  font: tokens.font,
  radius: tokens.radius,
  spacing: tokens.spacing,
};

export type IntwoTheme = typeof intwoTheme;
