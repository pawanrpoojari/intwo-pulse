import { Pressable, StyleSheet, Text } from "react-native";
import { useTheme } from "../../theme/ThemeProvider";

interface FabProps {
  label: string;
  onPress: () => void;
}

export function Fab({ label, onPress }: FabProps) {
  const theme = useTheme();

  return (
    <Pressable
      accessibilityRole="button"
      onPress={onPress}
      style={({ pressed }) => [
        styles.fab,
        {
          backgroundColor: theme.colors.accent,
          borderRadius: theme.radius.pill,
          opacity: pressed ? 0.92 : 1,
          shadowColor: theme.colors.cardShadow,
        },
      ]}
    >
      <Text style={[styles.plus, { color: theme.colors.white }]}>+</Text>
      <Text style={[styles.label, { color: theme.colors.white }]}>{label}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  fab: {
    position: "absolute",
    right: 20,
    bottom: 24,
    flexDirection: "row",
    alignItems: "center",
    paddingHorizontal: 18,
    paddingVertical: 14,
    gap: 6,
    elevation: 4,
    shadowOffset: { width: 0, height: 4 },
    shadowOpacity: 0.25,
    shadowRadius: 8,
  },
  plus: {
    fontSize: 22,
    fontWeight: "700",
    lineHeight: 22,
  },
  label: {
    fontSize: 15,
    fontWeight: "700",
  },
});
