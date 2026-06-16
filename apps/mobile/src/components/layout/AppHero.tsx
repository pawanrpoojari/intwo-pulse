import type { ReactNode } from "react";
import { StyleSheet, Text, View, type ViewStyle } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";
import { useTheme } from "../../theme/ThemeProvider";

interface AppHeroProps {
  title: string;
  subtitle?: string;
  compact?: boolean;
  rightAction?: ReactNode;
  style?: ViewStyle;
}

export function AppHero({ title, subtitle, compact = false, rightAction, style }: AppHeroProps) {
  const theme = useTheme();
  const insets = useSafeAreaInsets();

  return (
    <View
      style={[
        styles.wrap,
        {
          backgroundColor: theme.colors.accent,
          paddingTop: insets.top + (compact ? 8 : 16),
          paddingBottom: compact ? 16 : 28,
        },
        style,
      ]}
    >
      <View style={[styles.blob, styles.blobTopRight, { backgroundColor: theme.colors.white }]} />
      <View style={[styles.blob, styles.blobBottomLeft, { backgroundColor: theme.colors.white }]} />

      <View style={styles.row}>
        <View style={styles.textCol}>
          <Text style={[styles.brand, { color: theme.colors.white }]}>Intwo Pulse</Text>
          <Text style={[styles.title, { color: theme.colors.white }]}>{title}</Text>
          {subtitle ? (
            <Text style={[styles.subtitle, { color: theme.colors.white }]}>{subtitle}</Text>
          ) : null}
        </View>
        {rightAction}
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: {
    paddingHorizontal: 20,
    overflow: "hidden",
    position: "relative",
  },
  blob: {
    position: "absolute",
    borderRadius: 999,
    opacity: 0.1,
  },
  blobTopRight: {
    width: 180,
    height: 180,
    top: -40,
    right: -50,
  },
  blobBottomLeft: {
    width: 140,
    height: 140,
    bottom: -50,
    left: -30,
  },
  row: {
    flexDirection: "row",
    alignItems: "flex-start",
    justifyContent: "space-between",
    zIndex: 1,
  },
  textCol: { flex: 1, paddingRight: 8 },
  brand: {
    fontSize: 11,
    letterSpacing: 1.4,
    fontWeight: "700",
    opacity: 0.85,
    marginBottom: 6,
  },
  title: {
    fontSize: 26,
    fontWeight: "700",
    lineHeight: 32,
  },
  subtitle: {
    fontSize: 14,
    marginTop: 6,
    opacity: 0.92,
    lineHeight: 20,
  },
});
