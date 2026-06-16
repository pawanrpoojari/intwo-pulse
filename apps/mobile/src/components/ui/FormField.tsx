import { StyleSheet, Text, TextInput, View, type TextInputProps } from "react-native";
import { useTheme } from "../../theme/ThemeProvider";

interface FormFieldProps extends TextInputProps {
  label: string;
}

export function FormField({ label, style, editable = true, ...rest }: FormFieldProps) {
  const theme = useTheme();
  const readOnly = editable === false;

  return (
    <View style={styles.wrap}>
      <Text style={[styles.label, { color: theme.colors.textMuted }]}>{label}</Text>
      <TextInput
        {...rest}
        editable={editable}
        placeholderTextColor={theme.colors.textMuted}
        style={[
          styles.input,
          {
            color: theme.colors.textPrimary,
            backgroundColor: readOnly ? theme.colors.backgroundAlt : theme.colors.background,
            borderColor: theme.colors.border,
            borderRadius: theme.radius.md,
          },
          style,
        ]}
      />
    </View>
  );
}

export function ReadOnlyField({ label, value }: { label: string; value: string }) {
  return <FormField label={label} value={value} editable={false} />;
}

const styles = StyleSheet.create({
  wrap: { marginBottom: 16 },
  label: { fontSize: 12, fontWeight: "600", marginBottom: 6, letterSpacing: 0.5 },
  input: {
    borderWidth: 1,
    paddingHorizontal: 14,
    paddingVertical: 12,
    fontSize: 16,
    minHeight: 48,
  },
});
