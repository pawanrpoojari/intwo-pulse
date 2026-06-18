import { Stack, useLocalSearchParams, useRouter } from "expo-router";
import { useEffect, useState } from "react";
import {
  Alert,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  View,
} from "react-native";
import {
  useDeleteLine,
  usePrMetadata,
  usePurchaseRequisition,
  useSubmitPurchaseRequisition,
  useUpdatePurchaseRequisition,
} from "../../../src/api/hooks";
import { PrWorkflowStatus } from "../../../src/api/types";
import { DatePickerField } from "../../../src/components/ui/DatePickerField";
import { FormField, ReadOnlyField } from "../../../src/components/ui/FormField";
import { PrimaryButton } from "../../../src/components/ui/PrimaryButton";
import { DetailSkeleton } from "../../../src/components/ui/Skeleton";
import { StatusPill } from "../../../src/components/ui/StatusPill";
import { useTheme } from "../../../src/theme/ThemeProvider";
import {
  formatDate,
  formatMoney,
  isDraft,
  metadataLabel,
} from "../../../src/utils/prFormat";

export default function PurchaseRequisitionDetailScreen() {
  const theme = useTheme();
  const router = useRouter();
  const { id } = useLocalSearchParams<{ id: string }>();
  const requisitionId = id ?? "";

  const detailQuery = usePurchaseRequisition(requisitionId);
  const metadataQuery = usePrMetadata();
  const updateMutation = useUpdatePurchaseRequisition(requisitionId);
  const submitMutation = useSubmitPurchaseRequisition(requisitionId);
  const deleteLineMutation = useDeleteLine(requisitionId);

  const [deliveryDate, setDeliveryDate] = useState<string | null>(null);
  const [justification, setJustification] = useState("");
  const [notes, setNotes] = useState("");
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const requisition = detailQuery.data;
  const editable = requisition ? isDraft(requisition.workflowStatus) : false;
  const currency = requisition?.currency ?? "USD";

  useEffect(() => {
    if (!requisition) {
      return;
    }
    setDeliveryDate(requisition.deliveryDate);
    setJustification(requisition.justification ?? "");
    setNotes(requisition.notes ?? "");
  }, [requisition]);

  const headerVendor = requisition?.lines[0]?.vendor ?? null;

  const saveHeader = async () => {
    setError(null);
    setMessage(null);
    try {
      await updateMutation.mutateAsync({
        deliveryDate,
        justification,
        notes,
      });
      setMessage("Changes saved.");
    } catch (e) {
      setError(e instanceof Error ? e.message : "Could not save changes.");
    }
  };

  const submitRequisition = async () => {
    setError(null);
    setMessage(null);
    try {
      if (editable) {
        await updateMutation.mutateAsync({
          deliveryDate,
          justification,
          notes,
        });
      }
      const result = await submitMutation.mutateAsync(undefined);
      setMessage(result.message);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Submit failed.");
    }
  };

  const confirmDeleteLine = (lineId: string, lineNumber: number) => {
    Alert.alert("Delete line?", `Remove line ${lineNumber}?`, [
      { text: "Cancel", style: "cancel" },
      {
        text: "Delete",
        style: "destructive",
        onPress: () => {
          void deleteLineMutation.mutateAsync(lineId);
        },
      },
    ]);
  };

  if (detailQuery.isLoading || !requisition) {
    return (
      <>
        <Stack.Screen options={{ title: "Requisition" }} />
        <DetailSkeleton />
      </>
    );
  }

  if (detailQuery.isError) {
    return (
      <>
        <Stack.Screen options={{ title: "Requisition" }} />
        <View style={{ padding: 24 }}>
          <Text style={{ color: theme.colors.danger }}>
            Could not load this requisition.
          </Text>
        </View>
      </>
    );
  }

  return (
    <>
      <Stack.Screen options={{ title: requisition.requisitionNumber }} />
      <ScrollView
        style={{ flex: 1, backgroundColor: theme.colors.backgroundAlt }}
        contentContainerStyle={{ padding: theme.spacing.lg, paddingBottom: 120 }}
      >
        <View
          style={[
            styles.summaryCard,
            {
              backgroundColor: theme.colors.background,
              borderColor: theme.colors.border,
              borderRadius: theme.radius.lg,
              marginBottom: theme.spacing.md,
            },
          ]}
        >
          <View style={styles.headerRow}>
            <StatusPill status={requisition.workflowStatus} />
          </View>

          <ReadOnlyField label="Requisition number" value={requisition.requisitionNumber} />
          <ReadOnlyField label="Requester" value={requisition.requester} />
          <ReadOnlyField
            label="Total amount"
            value={formatMoney(requisition.totalAmount, requisition.currency)}
          />
        </View>

        <View
          style={[
            styles.summaryCard,
            {
              backgroundColor: theme.colors.background,
              borderColor: theme.colors.border,
              borderRadius: theme.radius.lg,
            },
          ]}
        >
          {editable ? (
            <>
              <DatePickerField
                label="Requested / delivery date"
                value={deliveryDate}
                onChange={setDeliveryDate}
              />
              <ReadOnlyField
                label="Primary vendor (from lines)"
                value={
                  headerVendor
                    ? metadataLabel(metadataQuery.data?.vendors ?? [], headerVendor)
                    : "—"
                }
              />
              <FormField
                label="Business justification"
                value={justification}
                onChangeText={setJustification}
                multiline
                numberOfLines={4}
                textAlignVertical="top"
                style={{ minHeight: 100 }}
              />
              <FormField
                label="Notes"
                value={notes}
                onChangeText={setNotes}
                multiline
                numberOfLines={3}
                textAlignVertical="top"
                style={{ minHeight: 80 }}
              />
              <PrimaryButton
                label="Save header"
                loading={updateMutation.isPending}
                onPress={() => void saveHeader()}
              />
            </>
          ) : (
            <>
              <ReadOnlyField label="Requested date" value={formatDate(requisition.deliveryDate)} />
              <ReadOnlyField label="Justification" value={requisition.justification ?? "—"} />
              <ReadOnlyField label="Notes" value={requisition.notes ?? "—"} />
            </>
          )}
        </View>

        {message && (
          <Text style={[styles.banner, { color: theme.colors.success }]}>{message}</Text>
        )}
        {error && <Text style={[styles.banner, { color: theme.colors.danger }]}>{error}</Text>}

        <Text style={[styles.sectionTitle, { color: theme.colors.textPrimary }]}>Line items</Text>

        {requisition.lines.map((line) => (
          <Pressable
            key={line.id}
            accessibilityRole="button"
            onPress={() =>
              editable
                ? router.push({
                    pathname: "/(app)/pr/line-editor",
                    params: { requisitionId, lineId: line.id },
                  })
                : undefined
            }
            onLongPress={
              editable ? () => confirmDeleteLine(line.id, line.lineNumber) : undefined
            }
            style={[
              styles.lineCard,
              {
                backgroundColor: theme.colors.background,
                borderColor: theme.colors.border,
                borderRadius: theme.radius.lg,
              },
            ]}
          >
            <Text style={[styles.lineTitle, { color: theme.colors.textPrimary }]}>
              Line {line.lineNumber}: {line.description}
            </Text>
            <Text style={{ color: theme.colors.textMuted, fontSize: 13, marginTop: 4 }}>
              {line.buyingLegalEntity ? `${line.buyingLegalEntity} · ` : ""}
              {line.category} · {line.quantity} {line.unit} × {formatMoney(line.unitPrice, currency)}
            </Text>
            <Text style={[styles.lineAmount, { color: theme.colors.accent }]}>
              {formatMoney(line.amount, currency)}
            </Text>
          </Pressable>
        ))}

        {editable && (
          <PrimaryButton
            label="Add line"
            onPress={() =>
              router.push({
                pathname: "/(app)/pr/line-editor",
                params: { requisitionId },
              })
            }
          />
        )}
      </ScrollView>

      {editable && requisition.workflowStatus === PrWorkflowStatus.Draft && (
        <View
          style={[
            styles.footer,
            {
              backgroundColor: theme.colors.background,
              borderTopColor: theme.colors.border,
              padding: theme.spacing.lg,
            },
          ]}
        >
          <PrimaryButton
            label="Submit requisition"
            loading={submitMutation.isPending || updateMutation.isPending}
            onPress={() => void submitRequisition()}
          />
        </View>
      )}
    </>
  );
}

const styles = StyleSheet.create({
  summaryCard: {
    borderWidth: 1,
    padding: 16,
  },
  headerRow: {
    flexDirection: "row",
    alignItems: "center",
    gap: 10,
    marginBottom: 16,
  },
  sectionTitle: {
    fontSize: 18,
    fontWeight: "700",
    marginTop: 24,
    marginBottom: 12,
  },
  lineCard: {
    borderWidth: 1,
    padding: 14,
    marginBottom: 10,
  },
  lineTitle: { fontSize: 16, fontWeight: "600" },
  lineAmount: { fontSize: 16, fontWeight: "700", marginTop: 8 },
  banner: { marginTop: 12, fontSize: 14, lineHeight: 20 },
  footer: {
    position: "absolute",
    left: 0,
    right: 0,
    bottom: 0,
    borderTopWidth: StyleSheet.hairlineWidth,
  },
});
