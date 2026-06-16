import {
  createLightTheme,
  type BrandVariants,
  type Theme,
} from "@fluentui/react-components";
import { tokens } from "./tokens";

const brandRamp: BrandVariants = {
  10: "#001830",
  20: "#002848",
  30: "#003960",
  40: "#004578",
  50: "#005A9E",
  60: tokens.color.accent,
  70: tokens.color.accentLight,
  80: "#50B8F0",
  90: "#8FD0F7",
  100: "#C8E7FB",
  110: "#E3F3FD",
  120: "#F0F9FF",
  130: "#F8FCFF",
  140: "#FCFEFF",
  150: "#FFFFFF",
  160: "#FFFFFF",
};

export const intwoTheme: Theme = {
  ...createLightTheme(brandRamp),
  colorNeutralBackground1: tokens.color.background,
  colorNeutralBackground2: tokens.color.backgroundAlt,
  colorNeutralForeground1: tokens.color.textPrimary,
  colorNeutralForeground2: tokens.color.textSecondary,
  colorNeutralForeground3: tokens.color.textMuted,
  colorBrandBackground: tokens.color.accent,
  colorBrandBackgroundHover: tokens.color.accentHover,
  colorBrandForeground1: tokens.color.accent,
  fontFamilyBase: tokens.font.family,
  borderRadiusMedium: tokens.radius.md,
  borderRadiusLarge: tokens.radius.lg,
};

export { tokens };
