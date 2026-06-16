import { useEffect, useRef } from "react";
import { Animated, StyleSheet, View, type ViewStyle } from "react-native";
import { useTheme } from "../../theme/ThemeProvider";

interface SkeletonProps {
  width?: number | `${number}%`;
  height?: number;
  style?: ViewStyle;
  borderRadius?: number;
}

export function Skeleton({ width = "100%", height = 16, style, borderRadius }: SkeletonProps) {
  const theme = useTheme();
  const opacity = useRef(new Animated.Value(0.35)).current;

  useEffect(() => {
    const animation = Animated.loop(
      Animated.sequence([
        Animated.timing(opacity, { toValue: 0.75, duration: 700, useNativeDriver: true }),
        Animated.timing(opacity, { toValue: 0.35, duration: 700, useNativeDriver: true }),
      ]),
    );
    animation.start();
    return () => animation.stop();
  }, [opacity]);

  return (
    <Animated.View
      style={[
        styles.base,
        {
          width,
          height,
          borderRadius: borderRadius ?? theme.radius.sm,
          backgroundColor: theme.colors.border,
          opacity,
        },
        style,
      ]}
    />
  );
}

export function ListRowSkeleton() {
  const theme = useTheme();
  return (
    <View
      style={[
        styles.row,
        {
          backgroundColor: theme.colors.background,
          borderColor: theme.colors.border,
          borderRadius: theme.radius.lg,
        },
      ]}
    >
      <View style={styles.rowTop}>
        <Skeleton width={120} height={18} />
        <Skeleton width={72} height={24} borderRadius={999} />
      </View>
      <Skeleton width="85%" height={14} style={{ marginTop: 10 }} />
      <Skeleton width="60%" height={14} style={{ marginTop: 8 }} />
      <View style={styles.rowBottom}>
        <Skeleton width={100} height={14} />
        <Skeleton width={80} height={16} />
      </View>
    </View>
  );
}

export function DetailSkeleton() {
  const theme = useTheme();
  return (
    <View style={[styles.detail, { backgroundColor: theme.colors.backgroundAlt }]}>
      {Array.from({ length: 6 }).map((_, index) => (
        <View key={index} style={{ marginBottom: theme.spacing.md }}>
          <Skeleton width={80} height={12} />
          <Skeleton height={44} style={{ marginTop: 8 }} borderRadius={theme.radius.md} />
        </View>
      ))}
      <Skeleton width={140} height={18} style={{ marginTop: theme.spacing.lg }} />
      <ListRowSkeleton />
    </View>
  );
}

const styles = StyleSheet.create({
  base: { overflow: "hidden" },
  row: {
    borderWidth: 1,
    padding: 16,
    marginBottom: 12,
  },
  rowTop: {
    flexDirection: "row",
    justifyContent: "space-between",
    alignItems: "center",
  },
  rowBottom: {
    flexDirection: "row",
    justifyContent: "space-between",
    marginTop: 12,
  },
  detail: { flex: 1, padding: 24 },
});
