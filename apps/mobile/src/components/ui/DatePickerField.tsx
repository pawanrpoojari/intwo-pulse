import DateTimePicker, {
  type DateTimePickerEvent,
} from "@react-native-community/datetimepicker";
import { useState } from "react";
import { Platform, Pressable, StyleSheet, Text, View } from "react-native";
import { formatDate } from "../../utils/prFormat";
import { useTheme } from "../../theme/ThemeProvider";

interface DatePickerFieldProps {
  label: string;
  value: string | null | undefined;
  onChange: (isoDate: string) => void;
  disabled?: boolean;
}

export function DatePickerField({ label, value, onChange, disabled = false }: DatePickerFieldProps) {
  const theme = useTheme();
  const [show, setShow] = useState(false);
  const date = value ? new Date(`${value}T12:00:00`) : new Date();

  const handleChange = (_event: DateTimePickerEvent, selected?: Date) => {
    if (Platform.OS === "android") {
      setShow(false);
    }
    if (selected) {
      const iso = selected.toISOString().slice(0, 10);
      onChange(iso);
    }
  };

  return (
    <View style={styles.wrap}>
      <Text style={[styles.label, { color: theme.colors.textMuted }]}>{label}</Text>
      <Pressable
        accessibilityRole="button"
        disabled={disabled}
        onPress={() => setShow(true)}
        style={[
          styles.field,
          {
            backgroundColor: disabled ? theme.colors.backgroundAlt : theme.colors.background,
            borderColor: theme.colors.border,
            borderRadius: theme.radius.md,
          },
        ]}
      >
        <Text style={{ color: value ? theme.colors.textPrimary : theme.colors.textMuted }}>
          {value ? formatDate(value) : "Select date…"}
        </Text>
      </Pressable>
      {show && (
        <DateTimePicker
          value={date}
          mode="date"
          display={Platform.OS === "ios" ? "spinner" : "default"}
          onChange={handleChange}
        />
      )}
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
});
