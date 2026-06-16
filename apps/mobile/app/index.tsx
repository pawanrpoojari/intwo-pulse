import { Redirect } from "expo-router";
import { useState } from "react";
import {
  ActivityIndicator,
  Pressable,
  StyleSheet,
  Text,
  View,
} from "react-native";
import { useAuth } from "../src/auth/AuthContext";
import { REDIRECT_URI } from "../src/auth/authConfig";
import { useTheme } from "../src/theme/ThemeProvider";

export default function LoginScreen() {
  const theme = useTheme();
  const { isReady, isAuthenticated, signIn } = useAuth();
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  if (isReady && isAuthenticated) {
    return <Redirect href="/(app)/dashboard" />;
  }

  const handleSignIn = async () => {
    setError(null);
    setBusy(true);
    try {
      await signIn();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Sign-in failed.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <View style={[styles.container, { backgroundColor: theme.colors.background }]}>
      <View
        style={[
          styles.hero,
          {
            backgroundColor: theme.colors.accent,
            borderBottomLeftRadius: theme.radius.lg,
            borderBottomRightRadius: theme.radius.lg,
          },
        ]}
      >
        <Text style={[styles.logo, { color: theme.colors.white }]}>Intwo Pulse</Text>
        <Text style={[styles.tagline, { color: theme.colors.white }]}>
          Dynamics 365 in your pocket
        </Text>
      </View>

      <View style={[styles.body, { padding: theme.spacing.lg }]}>
        <Text style={[styles.sectionLabel, { color: theme.colors.textMuted }]}>
          SIGN IN
        </Text>
        <Text style={[styles.headline, { color: theme.colors.textPrimary }]}>
          Welcome back
        </Text>
        <Text style={[styles.subhead, { color: theme.colors.textSecondary }]}>
          Use your work Microsoft account. We only request access to the Intwo Pulse API —
          never directly to Dynamics.
        </Text>

        {error && (
          <Text style={[styles.error, { color: theme.colors.danger }]}>{error}</Text>
        )}

        <Pressable
          accessibilityRole="button"
          disabled={!isReady || busy}
          onPress={() => void handleSignIn()}
          style={({ pressed }) => [
            styles.button,
            {
              backgroundColor: theme.colors.accent,
              opacity: pressed || busy ? 0.85 : 1,
              borderRadius: theme.radius.md,
            },
          ]}
        >
          {busy || !isReady ? (
            <ActivityIndicator color={theme.colors.white} />
          ) : (
            <Text style={[styles.buttonText, { color: theme.colors.white }]}>
              Sign in with Microsoft
            </Text>
          )}
        </Pressable>

        {__DEV__ && (
          <View
            style={[
              styles.devBox,
              {
                backgroundColor: theme.colors.backgroundAlt,
                borderRadius: theme.radius.md,
                marginTop: theme.spacing.lg,
              },
            ]}
          >
            <Text style={[styles.devLabel, { color: theme.colors.textMuted }]}>
              Dev — Entra redirect URI
            </Text>
            <Text selectable style={[styles.devUri, { color: theme.colors.textSecondary }]}>
              {REDIRECT_URI}
            </Text>
          </View>
        )}
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1 },
  hero: {
    paddingTop: 80,
    paddingBottom: 48,
    paddingHorizontal: 24,
  },
  logo: { fontSize: 32, fontWeight: "700" },
  tagline: { fontSize: 16, marginTop: 8, opacity: 0.9 },
  body: { flex: 1 },
  sectionLabel: {
    fontSize: 12,
    letterSpacing: 1.2,
    fontWeight: "600",
    marginBottom: 8,
  },
  headline: { fontSize: 28, fontWeight: "700", marginBottom: 8 },
  subhead: { fontSize: 16, lineHeight: 24, marginBottom: 24 },
  error: { marginBottom: 12, fontSize: 14 },
  button: {
    paddingVertical: 14,
    alignItems: "center",
    justifyContent: "center",
    minHeight: 48,
  },
  buttonText: { fontSize: 16, fontWeight: "600" },
  devBox: { padding: 12 },
  devLabel: { fontSize: 11, fontWeight: "600", marginBottom: 4 },
  devUri: { fontSize: 12 },
});
