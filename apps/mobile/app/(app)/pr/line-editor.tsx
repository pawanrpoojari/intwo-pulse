import { Stack, useLocalSearchParams, useRouter } from "expo-router";
import { useEffect, useMemo, useState } from "react";
import { ScrollView, StyleSheet, Text, View } from "react-native";
import {
  useAddLine,
  usePrMetadata,
  usePurchaseRequisition,
  useUpdateLine,
} from "../../../src/api/hooks";
import { FormField, ReadOnlyField } from "../../../src/components/ui/FormField";
import { OptionPicker } from "../../../src/components/ui/OptionPicker";
import { PrimaryButton } from "../../../src/components/ui/PrimaryButton";
import { DetailSkeleton } from "../../../src/components/ui/Skeleton";
import { useTheme } from "../../../src/theme/ThemeProvider";
import { formatMoney } from "../../../src/utils/prFormat";

export default function LineEditorScreen() {
  const theme = useTheme();
  const router = useRouter();
  const { requisitionId, lineId } = useLocalSearchParams<{
    requisitionId: string;
    lineId?: string;
  }>();

  const isNew = !lineId;
  const detailQuery = usePurchaseRequisition(requisitionId ?? "");
  const metadataQuery = usePrMetadata();
  const addLineMutation = useAddLine(requisitionId ?? "");
  const updateLineMutation = useUpdateLine(requisitionId ?? "");

  const existingLine = detailQuery.data?.lines.find((line) => line.id === lineId);

  const [category, setCategory] = useState("");
  const [description, setDescription] = useState("");
  const [quantity, setQuantity] = useState("1");
  const [unit, setUnit] = useState("");
  const [unitPrice, setUnitPrice] = useState("");
  const [vendor, setVendor] = useState<string | null>(null);
  const [deliveryAddress, setDeliveryAddress] = useState("");
  const [error, setError] = useState<string | null>(null);

  const requisition = detailQuery.data;
  const currency = requisition?.currency ?? "USD";

  useEffect(() => {
    if (existingLine) {
      setCategory(existingLine.category);
      setDescription(existingLine.description);
      setQuantity(String(existingLine.quantity));
      setUnit(existingLine.unit);
      setUnitPrice(String(existingLine.unitPrice));
      setVendor(existingLine.vendor);
      setDeliveryAddress(existingLine.deliveryAddress ?? "");
      return;
    }

    if (requisition && isNew) {
      setUnit(metadataQuery.data?.units[0]?.code ?? "ea");
      setVendor(requisition.lines[0]?.vendor ?? metadataQuery.data?.vendors[0]?.code ?? null);
      setDeliveryAddress(requisition.lines[0]?.deliveryAddress ?? "DXB-HQ");
    }
  }, [existingLine, requisition, isNew, metadataQuery.data]);

  const amount = useMemo(() => {
    const qty = Number.parseFloat(quantity) || 0;
    const price = Number.parseFloat(unitPrice) || 0;
    return qty * price;
  }, [quantity, unitPrice]);

  const saveLine = async () => {
    setError(null);
    const qty = Number.parseFloat(quantity);
    const price = Number.parseFloat(unitPrice);

    if (!category || !description || !unit || Number.isNaN(qty) || Number.isNaN(price)) {
      setError("Please fill in category, description, quantity, unit, and unit price.");
      return;
    }

    try {
      if (isNew) {
        await addLineMutation.mutateAsync({
          category,
          description,
          quantity: qty,
          unit,
          unitPrice: price,
          vendor,
          deliveryAddress: deliveryAddress || null,
        });
      } else if (lineId) {
        await updateLineMutation.mutateAsync({
          lineId,
          body: {
            category,
            description,
            quantity: qty,
            unit,
            unitPrice: price,
            vendor,
            deliveryAddress: deliveryAddress || null,
          },
        });
      }
      router.back();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Could not save line.");
    }
  };

  if (detailQuery.isLoading || metadataQuery.isLoading) {
    return (
      <>
        <Stack.Screen options={{ title: isNew ? "Add line" : "Edit line" }} />
        <DetailSkeleton />
      </>
    );
  }

  return (
    <>
      <Stack.Screen options={{ title: isNew ? "Add line" : "Edit line" }} />
      <ScrollView
        style={{ flex: 1, backgroundColor: theme.colors.backgroundAlt }}
        contentContainerStyle={{ padding: theme.spacing.lg }}
      >
        <ReadOnlyField
          label="Header currency (default)"
          value={currency}
        />

        <OptionPicker
          label="Category"
          value={category}
          options={metadataQuery.data?.categories ?? []}
          valueKey="name"
          onChange={setCategory}
        />

        <FormField
          label="Description"
          value={description}
          onChangeText={setDescription}
          placeholder="What are you buying?"
        />

        <OptionPicker
          label="Unit of measure"
          value={unit}
          options={metadataQuery.data?.units ?? []}
          onChange={setUnit}
        />

        <FormField
          label="Quantity"
          value={quantity}
          onChangeText={setQuantity}
          keyboardType="decimal-pad"
        />

        <FormField
          label="Unit price"
          value={unitPrice}
          onChangeText={setUnitPrice}
          keyboardType="decimal-pad"
        />

        <ReadOnlyField label="Line amount (calculated)" value={formatMoney(amount, currency)} />

        <OptionPicker
          label="Vendor"
          value={vendor}
          options={metadataQuery.data?.vendors ?? []}
          onChange={setVendor}
          placeholder="Select vendor…"
        />

        <FormField
          label="Delivery address"
          value={deliveryAddress}
          onChangeText={setDeliveryAddress}
          placeholder="DXB-HQ"
        />

        {error && (
          <Text style={{ color: theme.colors.danger, marginBottom: 12, lineHeight: 20 }}>
            {error}
          </Text>
        )}

        <PrimaryButton
          label={isNew ? "Add line" : "Save line"}
          loading={addLineMutation.isPending || updateLineMutation.isPending}
          onPress={() => void saveLine()}
        />
      </ScrollView>
    </>
  );
}

const styles = StyleSheet.create({});
