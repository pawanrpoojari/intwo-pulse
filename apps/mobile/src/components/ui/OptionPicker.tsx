import { useState } from "react";
import {
  FlatList,
  Modal,
  Pressable,
  StyleSheet,
  Text,
  View,
} from "react-native";
import { useTheme } from "../../theme/ThemeProvider";

export interface PickerOption {
  code: string;
  name: string;
}

interface OptionPickerProps {
  label: string;
  value: string | null | undefined;
  options: PickerOption[];
  onChange: (value: string) => void;
  disabled?: boolean;
  placeholder?: string;
  /** Which field to store/compare — category uses name, vendor/currency use code. */
  valueKey?: "code" | "name";
}

export function OptionPicker({
  label,
  value,
  options,
  onChange,
  disabled = false,
  placeholder = "Select…",
  valueKey = "code",
}: OptionPickerProps) {
  const theme = useTheme();
  const [open, setOpen] = useState(false);
  const readValue = (option: PickerOption) => (valueKey === "name" ? option.name : option.code);
  const selected = options.find((option) => readValue(option) === value);

  return (
    <View style={styles.wrap}>
      <Text style={[styles.label, { color: theme.colors.textMuted }]}>{label}</Text>
      <Pressable
        accessibilityRole="button"
        disabled={disabled}
        onPress={() => setOpen(true)}
        style={[
          styles.field,
          {
            backgroundColor: disabled ? theme.colors.backgroundAlt : theme.colors.background,
            borderColor: theme.colors.border,
            borderRadius: theme.radius.md,
          },
        ]}
      >
        <Text style={{ color: selected ? theme.colors.textPrimary : theme.colors.textMuted }}>
          {selected ? `${selected.name}` : placeholder}
        </Text>
      </Pressable>

      <Modal visible={open} animationType="slide" transparent onRequestClose={() => setOpen(false)}>
        <Pressable style={styles.backdrop} onPress={() => setOpen(false)}>
          <Pressable
            style={[
              styles.sheet,
              {
                backgroundColor: theme.colors.background,
                borderTopLeftRadius: theme.radius.lg,
                borderTopRightRadius: theme.radius.lg,
              },
            ]}
            onPress={(event) => event.stopPropagation()}
          >
            <Text style={[styles.sheetTitle, { color: theme.colors.textPrimary }]}>{label}</Text>
            <FlatList
              data={options}
              keyExtractor={(item) => item.code}
              renderItem={({ item }) => (
                <Pressable
                  accessibilityRole="button"
                  onPress={() => {
                    onChange(readValue(item));
                    setOpen(false);
                  }}
                  style={({ pressed }) => [
                    styles.option,
                    {
                      backgroundColor: pressed ? theme.colors.backgroundAlt : theme.colors.background,
                      borderBottomColor: theme.colors.border,
                    },
                  ]}
                >
                  <Text style={{ color: theme.colors.textPrimary, fontWeight: "600" }}>{item.name}</Text>
                  <Text style={{ color: theme.colors.textMuted, fontSize: 13 }}>{item.code}</Text>
                </Pressable>
              )}
            />
          </Pressable>
        </Pressable>
      </Modal>
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: { marginBottom: 16 },
  label: { fontSize: 12, fontWeight: "600", marginBottom: 6, letterSpacing: 0.5 },
  field: {
    borderWidth: 1,
    paddingHorizontal: 14,
    paddingVertical: 12,
    minHeight: 48,
    justifyContent: "center",
  },
  backdrop: {
    flex: 1,
    justifyContent: "flex-end",
    backgroundColor: "rgba(26, 26, 46, 0.45)",
  },
  sheet: { maxHeight: "70%", paddingBottom: 24 },
  sheetTitle: {
    fontSize: 18,
    fontWeight: "700",
    paddingHorizontal: 20,
    paddingTop: 20,
    paddingBottom: 12,
  },
  option: {
    paddingHorizontal: 20,
    paddingVertical: 14,
    borderBottomWidth: StyleSheet.hairlineWidth,
  },
});
