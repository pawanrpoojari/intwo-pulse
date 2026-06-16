import { StyleSheet, Text, View } from "react-native";
import { useTheme } from "../../theme/ThemeProvider";

export function SectionHeader({ label }: { label: string }) {
  const theme = useTheme();

  return (
    <View style={styles.row}>
      <View style={[styles.accentBar, { backgroundColor: theme.colors.accentLight }]} />
      <Text style={[styles.label, { color: theme.colors.textMuted }]}>{label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  row: {
    flexDirection: "row",
    alignItems: "center",
    gap: 8,
    marginBottom: 12,
  },
  accentBar: {
    width: 4,
    height: 16,
    borderRadius: 2,
  },
  label: {
    fontSize: 12,
    letterSpacing: 1.2,
    fontWeight: "700",
  },
});
