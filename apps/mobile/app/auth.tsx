import { Redirect } from "expo-router";
import * as WebBrowser from "expo-web-browser";
import { ActivityIndicator, StyleSheet, Text, View } from "react-native";
import { useTheme } from "../src/theme/ThemeProvider";

/**
 * OAuth redirect landing route (matches redirect URI path "auth").
 * WebBrowser.maybeCompleteAuthSession() hands control back to promptAsync in signIn().
 */
WebBrowser.maybeCompleteAuthSession();

export default function AuthCallbackScreen() {
  const theme = useTheme();

  return (
    <View style={[styles.container, { backgroundColor: theme.colors.background }]}>
      <ActivityIndicator size="large" color={theme.colors.accent} />
      <Text style={[styles.text, { color: theme.colors.textMuted }]}>
        Completing sign-in…
      </Text>
      <Redirect href="/" />
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    gap: 16,
  },
  text: { fontSize: 14 },
});
