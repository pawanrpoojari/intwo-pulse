import { Stack } from "expo-router";
import { StatusBar } from "expo-status-bar";
import { ApiProvider } from "../src/api/ApiProvider";
import { AuthProvider } from "../src/auth/AuthContext";
import { ThemeProvider } from "../src/theme/ThemeProvider";

export default function RootLayout() {
  return (
    <ThemeProvider>
      <AuthProvider>
        <ApiProvider>
          <StatusBar style="auto" />
          <Stack screenOptions={{ headerShown: false }} />
        </ApiProvider>
      </AuthProvider>
    </ThemeProvider>
  );
}
