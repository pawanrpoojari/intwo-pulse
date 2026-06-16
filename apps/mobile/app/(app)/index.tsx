import { useRouter } from "expo-router";
import { Pressable, ScrollView, StyleSheet, Text, View } from "react-native";
import { useAuth } from "../../src/auth/AuthContext";
import { useProfile } from "../../src/api/hooks";
import { AppHero } from "../../src/components/layout/AppHero";
import { SectionHeader } from "../../src/components/layout/SectionHeader";
import { ModuleCard } from "../../src/components/ui/ModuleCard";
import { currentModules, futureModules } from "../../src/modules/dashboardModules";
import { useTheme } from "../../src/theme/ThemeProvider";

export default function HomeScreen() {
  const theme = useTheme();
  const router = useRouter();
  const { account, signOut } = useAuth();
  const profileQuery = useProfile();

  const firstName = account?.name?.split(" ")[0] ?? "there";
  const orgName = profileQuery.data?.customerName;

  return (
    <View style={[styles.root, { backgroundColor: theme.colors.backgroundAlt }]}>
      <AppHero
        title={`Hello, ${firstName}`}
        subtitle={orgName ? `${orgName} · ${account?.email ?? ""}` : (account?.email ?? "Signed in")}
        rightAction={
          <Pressable
            accessibilityRole="button"
            onPress={() => void signOut()}
            style={[styles.signOut, { backgroundColor: theme.colors.accentMuted }]}
          >
            <Text style={[styles.signOutText, { color: theme.colors.white }]}>Sign out</Text>
          </Pressable>
        }
      />

      <ScrollView contentContainerStyle={[styles.content, { padding: theme.spacing.lg }]}>
        <View
          style={[
            styles.quickStat,
            {
              backgroundColor: theme.colors.accentSurface,
              borderColor: theme.colors.accentLight,
              borderRadius: theme.radius.lg,
            },
          ]}
        >
          <Text style={[styles.quickStatLabel, { color: theme.colors.accent }]}>
            PROCUREMENT
          </Text>
          <Text style={[styles.quickStatTitle, { color: theme.colors.textPrimary }]}>
            Purchase Requisitions
          </Text>
          <Text style={[styles.quickStatBody, { color: theme.colors.textSecondary }]}>
            Create, review, and submit requisitions synced with Dynamics 365.
          </Text>
          <Pressable
            accessibilityRole="button"
            onPress={() => router.push("/(app)/pr")}
            style={[styles.quickStatButton, { backgroundColor: theme.colors.accent, borderRadius: theme.radius.md }]}
          >
            <Text style={[styles.quickStatButtonText, { color: theme.colors.white }]}>
              Open requisitions →
            </Text>
          </Pressable>
        </View>

        <SectionHeader label="CURRENT FEATURES" />
        {currentModules.map((module) => (
          <ModuleCard
            key={module.id}
            title={module.title}
            description={module.description}
            accent
            enabled={module.enabled}
            onPress={
              module.route ? () => router.push(module.route as "/(app)/pr") : undefined
            }
          />
        ))}

        <View style={{ marginTop: theme.spacing.md }}>
          <SectionHeader label="FUTURE MODULES" />
        </View>
        {futureModules.map((module) => (
          <ModuleCard
            key={module.id}
            title={module.title}
            description={module.description}
            enabled={false}
          />
        ))}
      </ScrollView>
    </View>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  content: { paddingBottom: 32 },
  signOut: {
    paddingHorizontal: 12,
    paddingVertical: 8,
    borderRadius: 8,
    marginTop: 4,
  },
  signOutText: { fontSize: 13, fontWeight: "600" },
  quickStat: {
    borderWidth: 1,
    padding: 20,
    marginBottom: 24,
  },
  quickStatLabel: {
    fontSize: 11,
    letterSpacing: 1.2,
    fontWeight: "700",
    marginBottom: 6,
  },
  quickStatTitle: { fontSize: 22, fontWeight: "700", marginBottom: 8 },
  quickStatBody: { fontSize: 15, lineHeight: 22, marginBottom: 16 },
  quickStatButton: {
    alignSelf: "flex-start",
    paddingHorizontal: 16,
    paddingVertical: 10,
  },
  quickStatButtonText: { fontSize: 14, fontWeight: "700" },
});
