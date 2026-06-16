import { Stack, useRouter } from "expo-router";
import { useEffect, useMemo, useState } from "react";
import { ScrollView, StyleSheet, Text, View } from "react-native";
import {
  useCreatePurchaseRequisition,
  usePrMetadata,
  useProfile,
} from "../../../src/api/hooks";
import { DatePickerField } from "../../../src/components/ui/DatePickerField";
import { FormField } from "../../../src/components/ui/FormField";
import { OptionPicker } from "../../../src/components/ui/OptionPicker";
import { PrimaryButton } from "../../../src/components/ui/PrimaryButton";
import { useTheme } from "../../../src/theme/ThemeProvider";

function defaultDeliveryDate(): string {
  const date = new Date();
  date.setDate(date.getDate() + 30);
  return date.toISOString().slice(0, 10);
}

export default function CreatePurchaseRequisitionScreen() {
  const theme = useTheme();
  const router = useRouter();
  const profileQuery = useProfile();
  const metadataQuery = usePrMetadata();
  const createMutation = useCreatePurchaseRequisition();

  const [legalEntity, setLegalEntity] = useState("USMF");
  const [currency, setCurrency] = useState("USD");
  const [deliveryDate, setDeliveryDate] = useState(defaultDeliveryDate());
  const [justification, setJustification] = useState("");
  const [notes, setNotes] = useState("");
  const [error, setError] = useState<string | null>(null);

  const legalEntityOptions = useMemo(() => {
    const entities = profileQuery.data?.legalEntities?.length
      ? profileQuery.data.legalEntities
      : ["USMF"];
    return entities.map((code) => ({ code, name: code }));
  }, [profileQuery.data?.legalEntities]);

  useEffect(() => {
    if (profileQuery.data?.legalEntities?.[0]) {
      setLegalEntity(profileQuery.data.legalEntities[0]);
    }
    if (metadataQuery.data?.currencies[0]) {
      setCurrency(metadataQuery.data.currencies[0].code);
    }
  }, [profileQuery.data, metadataQuery.data]);

  const handleCreate = async () => {
    setError(null);
    if (!justification.trim()) {
      setError("Please enter a business justification.");
      return;
    }

    try {
      const created = await createMutation.mutateAsync({
        legalEntity,
        currency,
        deliveryDate,
        justification: justification.trim(),
        notes: notes.trim() || null,
      });
      router.replace({
        pathname: "/(app)/pr/[id]",
        params: { id: created.id },
      });
    } catch (e) {
      setError(e instanceof Error ? e.message : "Could not create requisition.");
    }
  };

  return (
    <>
      <Stack.Screen options={{ title: "New Requisition" }} />
      <ScrollView
        style={{ flex: 1, backgroundColor: theme.colors.backgroundAlt }}
        contentContainerStyle={[styles.content, { padding: theme.spacing.lg }]}
      >
        <View
          style={[
            styles.intro,
            {
              backgroundColor: theme.colors.accentSurface,
              borderColor: theme.colors.accentLight,
              borderRadius: theme.radius.lg,
            },
          ]}
        >
          <Text style={[styles.introTitle, { color: theme.colors.accent }]}>
            NEW DRAFT
          </Text>
          <Text style={{ color: theme.colors.textSecondary, lineHeight: 22 }}>
            Creates a draft requisition in Dynamics 365. Add line items on the next screen, then
            submit when ready.
          </Text>
        </View>

        <OptionPicker
          label="Company (legal entity)"
          value={legalEntity}
          options={legalEntityOptions}
          onChange={setLegalEntity}
        />

        <OptionPicker
          label="Currency"
          value={currency}
          options={metadataQuery.data?.currencies ?? []}
          onChange={setCurrency}
        />

        <DatePickerField
          label="Requested / delivery date"
          value={deliveryDate}
          onChange={setDeliveryDate}
        />

        <FormField
          label="Business justification"
          value={justification}
          onChangeText={setJustification}
          placeholder="Why is this purchase needed?"
          multiline
          numberOfLines={4}
          textAlignVertical="top"
          style={{ minHeight: 100 }}
        />

        <FormField
          label="Notes (optional)"
          value={notes}
          onChangeText={setNotes}
          placeholder="Additional context for approvers"
          multiline
          numberOfLines={3}
          textAlignVertical="top"
          style={{ minHeight: 80 }}
        />

        {error && (
          <Text style={[styles.error, { color: theme.colors.danger }]}>{error}</Text>
        )}

        <PrimaryButton
          label="Create requisition"
          loading={createMutation.isPending}
          onPress={() => void handleCreate()}
        />
      </ScrollView>
    </>
  );
}

const styles = StyleSheet.create({
  content: { paddingBottom: 40 },
  intro: {
    borderWidth: 1,
    padding: 16,
    marginBottom: 20,
  },
  introTitle: {
    fontSize: 11,
    letterSpacing: 1.2,
    fontWeight: "700",
    marginBottom: 8,
  },
  error: { marginBottom: 12, lineHeight: 22 },
});
