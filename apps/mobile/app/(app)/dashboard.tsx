import { Stack, useRouter } from "expo-router";
import { Pressable, StyleSheet, Text, View } from "react-native";
import { useAuth } from "../../src/auth/AuthContext";
import { useTheme } from "../../src/theme/ThemeProvider";

export default function DashboardScreen() {
  const theme = useTheme();
  const router = useRouter();
  const { account, signOut } = useAuth();

  return (
    <>
      <Stack.Screen
        options={{
          title: "Dashboard",
          headerRight: () => (
            <Pressable onPress={() => void signOut()} accessibilityRole="button">
              <Text style={{ color: theme.colors.accent, fontWeight: "600" }}>Sign out</Text>
            </Pressable>
          ),
        }}
      />
      <View style={[styles.container, { backgroundColor: theme.colors.backgroundAlt }]}>
        <Text style={[styles.greeting, { color: theme.colors.textPrimary }]}>
          Hello{account?.name ? `, ${account.name.split(" ")[0]}` : ""}
        </Text>
        <Text style={[styles.sub, { color: theme.colors.textMuted, marginBottom: theme.spacing.lg }]}>
          {account?.email ?? "Signed in"}
        </Text>

        <Pressable
          accessibilityRole="button"
          onPress={() => router.push("/(app)/pr")}
          style={[
            styles.card,
            {
              backgroundColor: theme.colors.background,
              borderRadius: theme.radius.lg,
              borderColor: theme.colors.border,
              padding: theme.spacing.lg,
            },
          ]}
        >
          <Text style={[styles.cardLabel, { color: theme.colors.textMuted }]}>
            CURRENT FEATURE
          </Text>
          <Text style={[styles.cardTitle, { color: theme.colors.textPrimary }]}>
            Purchase Requisitions
          </Text>
          <Text style={[styles.cardBody, { color: theme.colors.textSecondary }]}>
            View and manage purchase requisitions from Dynamics 365.
          </Text>
          <Text style={[styles.link, { color: theme.colors.accent }]}>Open →</Text>
        </Pressable>

        <View
          style={[
            styles.card,
            styles.disabledCard,
            {
              backgroundColor: theme.colors.background,
              borderRadius: theme.radius.lg,
              borderColor: theme.colors.border,
              padding: theme.spacing.lg,
              marginTop: theme.spacing.md,
            },
          ]}
        >
          <Text style={[styles.cardLabel, { color: theme.colors.textMuted }]}>
            COMING SOON
          </Text>
          <Text style={[styles.cardTitle, { color: theme.colors.textMuted }]}>
            More modules
          </Text>
          <Text style={[styles.cardBody, { color: theme.colors.textMuted }]}>
            Purchase Orders, Expenses, and more will appear here.
          </Text>
        </View>
      </View>
    </>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, padding: 24 },
  greeting: { fontSize: 28, fontWeight: "700" },
  sub: { fontSize: 14, marginTop: 4 },
  card: { borderWidth: 1 },
  disabledCard: { opacity: 0.7 },
  cardLabel: { fontSize: 11, letterSpacing: 1, fontWeight: "600", marginBottom: 8 },
  cardTitle: { fontSize: 20, fontWeight: "700", marginBottom: 8 },
  cardBody: { fontSize: 15, lineHeight: 22 },
  link: { marginTop: 12, fontWeight: "600" },
});
