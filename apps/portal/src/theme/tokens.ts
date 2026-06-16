/**
 * Intwo Pulse brand tokens — single source of truth for colors, typography, spacing.
 * All UI must reference these tokens; never hardcode hex values in components.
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
    cardShadow: "0 4px 24px rgba(26, 26, 46, 0.08)",
    success: "#107C10",
    warning: "#CA5010",
    danger: "#D13438",
    white: "#FFFFFF",
  },
  font: {
    family: "'Inter', 'Segoe UI', system-ui, sans-serif",
    headlineWeight: "700",
    bodyWeight: "400",
    labelWeight: "600",
  },
  radius: {
    sm: "6px",
    md: "10px",
    lg: "12px",
    pill: "999px",
  },
  spacing: {
    xs: "4px",
    sm: "8px",
    md: "16px",
    lg: "24px",
    xl: "32px",
    xxl: "48px",
    section: "64px",
  },
  layout: {
    maxWidth: "1200px",
    navHeight: "64px",
  },
} as const;

export type IntwoTokens = typeof tokens;
