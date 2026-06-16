import { Pressable, ScrollView, StyleSheet, Text } from "react-native";
import { useTheme } from "../../theme/ThemeProvider";

interface FilterChip {
  label: string;
  value: string | undefined;
}

interface FilterChipsProps {
  chips: FilterChip[];
  selected: string | undefined;
  onSelect: (value: string | undefined) => void;
}

export function FilterChips({ chips, selected, onSelect }: FilterChipsProps) {
  const theme = useTheme();

  return (
    <ScrollView
      horizontal
      showsHorizontalScrollIndicator={false}
      contentContainerStyle={styles.row}
    >
      {chips.map((chip) => {
        const active = selected === chip.value;
        return (
          <Pressable
            key={chip.label}
            accessibilityRole="button"
            onPress={() => onSelect(chip.value)}
            style={[
              styles.chip,
              {
                borderRadius: theme.radius.pill,
                borderColor: active ? theme.colors.accent : theme.colors.border,
                backgroundColor: active ? `${theme.colors.accent}18` : theme.colors.background,
              },
            ]}
          >
            <Text
              style={{
                color: active ? theme.colors.accent : theme.colors.textSecondary,
                fontWeight: active ? "600" : "500",
                fontSize: 13,
              }}
            >
              {chip.label}
            </Text>
          </Pressable>
        );
      })}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  row: { gap: 8, paddingVertical: 4 },
  chip: {
    borderWidth: 1,
    paddingHorizontal: 14,
    paddingVertical: 8,
  },
});
