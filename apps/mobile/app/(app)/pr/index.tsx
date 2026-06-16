import { Stack } from "expo-router";
import { StyleSheet, Text, View } from "react-native";
import { useTheme } from "../../../src/theme/ThemeProvider";

export default function PurchaseRequisitionsPlaceholder() {
  const theme = useTheme();

  return (
    <>
      <Stack.Screen options={{ title: "Purchase Requisitions" }} />
      <View style={[styles.container, { backgroundColor: theme.colors.backgroundAlt }]}>
        <Text style={[styles.label, { color: theme.colors.textMuted }]}>PLACEHOLDER</Text>
        <Text style={[styles.title, { color: theme.colors.textPrimary }]}>
          Purchase Requisitions
        </Text>
        <Text style={[styles.body, { color: theme.colors.textSecondary }]}>
          The PR list, detail, and line screens will connect to{" "}
          <Text style={{ fontWeight: "600" }}>GET /api/v1/purchase-requisitions</Text> in the
          next phase. Navigation from Dashboard is wired and ready.
        </Text>
      </View>
    </>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, padding: 24 },
  label: { fontSize: 11, letterSpacing: 1, fontWeight: "600", marginBottom: 8 },
  title: { fontSize: 24, fontWeight: "700", marginBottom: 12 },
  body: { fontSize: 16, lineHeight: 24 },
});
