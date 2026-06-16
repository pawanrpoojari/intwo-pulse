import { Pressable, StyleSheet, Text, View } from "react-native";
import { useTheme } from "../../theme/ThemeProvider";

interface ModuleCardProps {
  title: string;
  description: string;
  enabled: boolean;
  accent?: boolean;
  onPress?: () => void;
}

export function ModuleCard({
  title,
  description,
  enabled,
  accent = false,
  onPress,
}: ModuleCardProps) {
  const theme = useTheme();

  return (
    <Pressable
      accessibilityRole="button"
      disabled={!enabled}
      onPress={onPress}
      style={({ pressed }) => [
        styles.card,
        {
          backgroundColor: enabled && accent ? theme.colors.accentSurface : theme.colors.background,
          borderRadius: theme.radius.lg,
          borderColor: enabled && accent ? theme.colors.accentLight : theme.colors.border,
          padding: theme.spacing.lg,
          opacity: !enabled ? 0.7 : pressed ? 0.94 : 1,
        },
      ]}
    >
      {enabled && accent && (
        <View style={[styles.accentStrip, { backgroundColor: theme.colors.accent }]} />
      )}
      <Text
        style={[
          styles.title,
          { color: enabled ? theme.colors.textPrimary : theme.colors.textMuted },
        ]}
      >
        {title}
      </Text>
      <Text
        style={[
          styles.body,
          { color: enabled ? theme.colors.textSecondary : theme.colors.textMuted },
        ]}
      >
        {description}
      </Text>
      {enabled ? (
        <Text style={[styles.link, { color: theme.colors.accent }]}>Open →</Text>
      ) : (
        <View
          style={[
            styles.badge,
            { backgroundColor: theme.colors.backgroundAlt, borderRadius: theme.radius.pill },
          ]}
        >
          <Text style={[styles.badgeText, { color: theme.colors.textMuted }]}>Coming soon</Text>
        </View>
      )}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  card: {
    borderWidth: 1,
    marginBottom: 12,
    overflow: "hidden",
  },
  accentStrip: {
    position: "absolute",
    left: 0,
    top: 0,
    bottom: 0,
    width: 4,
  },
  title: { fontSize: 20, fontWeight: "700", marginBottom: 8 },
  body: { fontSize: 15, lineHeight: 22 },
  link: { marginTop: 12, fontWeight: "700" },
  badge: { alignSelf: "flex-start", marginTop: 12, paddingHorizontal: 10, paddingVertical: 4 },
  badgeText: { fontSize: 12, fontWeight: "600" },
});
