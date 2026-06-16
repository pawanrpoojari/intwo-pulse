import { StyleSheet, Text, View } from "react-native";
import { PrWorkflowStatus } from "../../api/types";
import { useTheme } from "../../theme/ThemeProvider";
import { prStatusColors, prStatusLabel } from "../../utils/prFormat";

export function StatusPill({ status }: { status: PrWorkflowStatus }) {
  const theme = useTheme();
  const colors = prStatusColors(status, theme);

  return (
    <View style={[styles.pill, { backgroundColor: colors.background, borderRadius: theme.radius.pill }]}>
      <Text style={[styles.text, { color: colors.text }]}>{prStatusLabel(status)}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  pill: {
    paddingHorizontal: 10,
    paddingVertical: 4,
  },
  text: {
    fontSize: 12,
    fontWeight: "600",
  },
});
