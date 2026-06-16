import { Stack } from "expo-router";
import { useTheme } from "../../../src/theme/ThemeProvider";

export default function PrLayout() {
  const theme = useTheme();

  return (
    <Stack
      screenOptions={{
        headerStyle: { backgroundColor: theme.colors.accent },
        headerTintColor: theme.colors.white,
        headerTitleStyle: { color: theme.colors.white, fontWeight: "700" },
        headerShadowVisible: false,
        contentStyle: { backgroundColor: theme.colors.backgroundAlt },
      }}
    />
  );
}
