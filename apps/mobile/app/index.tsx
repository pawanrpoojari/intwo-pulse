import { Redirect, Stack, useRouter, type Href } from "expo-router";
import { useEffect, useState } from "react";
import {
  ActivityIndicator,
  Linking,
  Pressable,
  StyleSheet,
  Text,
  View,
} from "react-native";
import {
  fetchProfile,
  isProfileNotFound,
  prefetchProfile,
  useProfile,
  useRegisterMutation,
} from "../src/api/hooks";
import { UserStatus, ApiError } from "../src/api/types";
import { useAuth } from "../src/auth/AuthContext";
import { API_BASE_URL, REDIRECT_URI } from "../src/auth/authConfig";
import { PrimaryButton } from "../src/components/ui/PrimaryButton";
import { AppLogo } from "../src/components/ui/AppLogo";
import { ADMIN_CONTACT_EMAIL } from "../src/modules/dashboardModules";
import { useTheme } from "../src/theme/ThemeProvider";

const APP_HOME = "/(app)/" as Href;

export default function LoginScreen() {
  const theme = useTheme();
  const router = useRouter();
  const { isReady, isAuthenticated, signIn, signOut } = useAuth();
  const [completingSignIn, setCompletingSignIn] = useState(false);
  const profileQuery = useProfile(isReady && isAuthenticated && !completingSignIn);

  // Warm the profile cache when restoring an existing session — not during active sign-in.
  useEffect(() => {
    if (isReady && isAuthenticated && !completingSignIn) {
      void prefetchProfile();
    }
  }, [isReady, isAuthenticated, completingSignIn]);

  if (isReady && isAuthenticated && profileQuery.isSuccess) {
    if (profileQuery.data.status === UserStatus.Approved) {
      return <Redirect href={APP_HOME} />;
    }
  }

  // Only block the whole screen when restoring an existing session — not during button sign-in.
  if (
    isReady &&
    isAuthenticated &&
    profileQuery.isPending &&
    !profileQuery.data &&
    !profileQuery.isError &&
    !completingSignIn
  ) {
    return (
      <View style={[styles.center, { backgroundColor: theme.colors.background }]}>
        <ActivityIndicator size="large" color={theme.colors.accent} />
        <Text style={[styles.loadingText, { color: theme.colors.textMuted }]}>
          Loading your profile…
        </Text>
      </View>
    );
  }

  if (
    isReady &&
    isAuthenticated &&
    profileQuery.isSuccess &&
    profileQuery.data.status === UserStatus.Pending
  ) {
    return (
      <>
        <Stack.Screen options={{ headerShown: false }} />
        <AwaitingApprovalView email={profileQuery.data.email} onSignOut={() => void signOut()} />
      </>
    );
  }

  const needsRegistration =
    isReady &&
    isAuthenticated &&
    profileQuery.isError &&
    isProfileNotFound(profileQuery.error);

  return (
    <>
      <Stack.Screen options={{ headerShown: false }} />
      <LoginForm
        isReady={isReady}
        isAuthenticated={isAuthenticated}
        needsRegistration={needsRegistration}
        signIn={() => signIn()}
        onSignedIn={async () => {
          const profile = await fetchProfile();
          if (profile.status === UserStatus.Approved) {
            router.replace(APP_HOME);
          }
        }}
        onCompletingSignInChange={setCompletingSignIn}
      />
    </>
  );
}

function LoginForm({
  isReady,
  isAuthenticated,
  needsRegistration,
  signIn,
  onSignedIn,
  onCompletingSignInChange,
}: {
  isReady: boolean;
  isAuthenticated: boolean;
  needsRegistration: boolean;
  signIn: () => Promise<unknown>;
  onSignedIn: () => Promise<void>;
  onCompletingSignInChange: (busy: boolean) => void;
}) {
  const theme = useTheme();
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState<"signin" | "register" | null>(null);
  const registerMutation = useRegisterMutation();

  const handleSignIn = async () => {
    setError(null);
    setBusy("signin");
    onCompletingSignInChange(true);
    try {
      if (!isAuthenticated) {
        await signIn();
      }
      await onSignedIn();
    } catch (e) {
      if (isProfileNotFound(e)) {
        return;
      }
      if (e instanceof ApiError) {
        setError(e.message);
        return;
      }
      setError(e instanceof Error ? e.message : "Sign-in failed.");
    } finally {
      setBusy(null);
      onCompletingSignInChange(false);
    }
  };

  const handleRegister = async () => {
    setError(null);
    setBusy("register");
    try {
      if (!isAuthenticated) {
        await signIn();
      }
      await registerMutation.mutateAsync();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Registration failed.");
    } finally {
      setBusy(null);
    }
  };

  const contactAdmin = () => {
    void Linking.openURL(`mailto:${ADMIN_CONTACT_EMAIL}?subject=Intwo%20Pulse%20access%20request`);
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
        <AppLogo size={88} style={styles.logo} />
        <Text style={[styles.tagline, { color: theme.colors.white }]}>
          Dynamics 365 in your pocket
        </Text>
      </View>

      <View style={[styles.body, { padding: theme.spacing.lg }]}>
        <Text style={[styles.sectionLabel, { color: theme.colors.textMuted }]}>WELCOME</Text>
        <Text style={[styles.headline, { color: theme.colors.textPrimary }]}>
          Sign in to continue
        </Text>
        <Text style={[styles.subhead, { color: theme.colors.textSecondary }]}>
          Use your work Microsoft account. We only request access to the Intwo Pulse API — never
          directly to Dynamics.
        </Text>

        {needsRegistration && (
          <Text style={[styles.info, { color: theme.colors.warning }]}>
            You are signed in but not registered yet. Tap Register New Account to request access.
          </Text>
        )}

        {error && <Text style={[styles.error, { color: theme.colors.danger }]}>{error}</Text>}

        <PrimaryButton
          label={busy === "signin" ? "Signing in…" : "Sign in with Microsoft"}
          loading={busy === "signin"}
          disabled={!isReady || busy !== null}
          onPress={() => void handleSignIn()}
        />

        <View style={{ height: theme.spacing.sm }} />

        <PrimaryButton
          label="Register New Account"
          loading={busy === "register"}
          disabled={!isReady || busy !== null}
          onPress={() => void handleRegister()}
        />

        <Pressable accessibilityRole="link" onPress={contactAdmin} style={styles.contactLink}>
          <Text style={[styles.contactText, { color: theme.colors.accent }]}>
            Contact Administrator
          </Text>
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
            <Text style={[styles.devLabel, { color: theme.colors.textMuted, marginTop: 8 }]}>
              Dev — API base URL
            </Text>
            <Text selectable style={[styles.devUri, { color: theme.colors.textSecondary }]}>
              {API_BASE_URL}
            </Text>
          </View>
        )}
      </View>
    </View>
  );
}

function AwaitingApprovalView({
  email,
  onSignOut,
}: {
  email: string;
  onSignOut: () => void;
}) {
  const theme = useTheme();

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
        <AppLogo size={72} style={styles.logo} />
      </View>
      <View style={[styles.body, { padding: theme.spacing.lg }]}>
        <Text style={[styles.sectionLabel, { color: theme.colors.textMuted }]}>REGISTRATION</Text>
        <Text style={[styles.headline, { color: theme.colors.textPrimary }]}>
          Awaiting approval
        </Text>
        <Text style={[styles.subhead, { color: theme.colors.textSecondary }]}>
          Your account ({email}) is registered and pending review. An Intwo administrator will
          approve your access and assign your organization. You will receive an email when you can
          sign in.
        </Text>
        <PrimaryButton label="Sign out" onPress={onSignOut} />
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1 },
  center: { flex: 1, alignItems: "center", justifyContent: "center", gap: 12 },
  loadingText: { fontSize: 14 },
  hero: {
    paddingTop: 80,
    paddingBottom: 48,
    paddingHorizontal: 24,
  },
  logo: { marginBottom: 12 },
  tagline: { fontSize: 16, opacity: 0.9 },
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
  info: { marginBottom: 12, fontSize: 14, lineHeight: 20 },
  contactLink: { marginTop: 20, alignItems: "center", paddingVertical: 8 },
  contactText: { fontSize: 15, fontWeight: "600" },
  devBox: { padding: 12 },
  devLabel: { fontSize: 11, fontWeight: "600", marginBottom: 4 },
  devUri: { fontSize: 12 },
});
