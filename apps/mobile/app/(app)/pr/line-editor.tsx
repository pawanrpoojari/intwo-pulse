import { Stack, useLocalSearchParams, useRouter } from "expo-router";
import { useEffect, useMemo, useState } from "react";
import { ScrollView, StyleSheet, Text } from "react-native";
import {
  useAddLine,
  usePrMetadata,
  useProfile,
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
  const profileQuery = useProfile();
  const addLineMutation = useAddLine(requisitionId ?? "");
  const updateLineMutation = useUpdateLine(requisitionId ?? "");

  const existingLine = detailQuery.data?.lines.find((line) => line.id === lineId);

  const [buyingLegalEntity, setBuyingLegalEntity] = useState("");
  const [category, setCategory] = useState("");
  const [description, setDescription] = useState("");
  const [quantity, setQuantity] = useState("1");
  const [unit, setUnit] = useState("");
  const [unitPrice, setUnitPrice] = useState("");
  const [deliveryAddress, setDeliveryAddress] = useState("");
  const [error, setError] = useState<string | null>(null);

  const requisition = detailQuery.data;
  const currency = requisition?.currency ?? "USD";

  const buyingLegalEntityOptions = useMemo(() => {
    const entities = profileQuery.data?.legalEntities?.length
      ? profileQuery.data.legalEntities
      : ["USMF"];
    return entities.map((code) => ({ code, name: code }));
  }, [profileQuery.data?.legalEntities]);

  useEffect(() => {
    if (existingLine) {
      setBuyingLegalEntity(existingLine.buyingLegalEntity ?? "");
      setCategory(existingLine.category);
      setDescription(existingLine.description);
      setQuantity(String(existingLine.quantity));
      setUnit(existingLine.unit);
      setUnitPrice(String(existingLine.unitPrice));
      setDeliveryAddress(existingLine.deliveryAddress ?? "");
      return;
    }

    if (requisition && isNew) {
      setBuyingLegalEntity(
        requisition.lines[0]?.buyingLegalEntity
          ?? profileQuery.data?.legalEntities[0]
          ?? buyingLegalEntityOptions[0]?.code
          ?? "",
      );
      setUnit(metadataQuery.data?.units[0]?.code ?? "ea");
      setDeliveryAddress(requisition.lines[0]?.deliveryAddress ?? "DXB-HQ");
    }
  }, [
    existingLine,
    requisition,
    isNew,
    metadataQuery.data,
    profileQuery.data?.legalEntities,
    buyingLegalEntityOptions,
  ]);

  const amount = useMemo(() => {
    const qty = Number.parseFloat(quantity) || 0;
    const price = Number.parseFloat(unitPrice) || 0;
    return qty * price;
  }, [quantity, unitPrice]);

  const saveLine = async () => {
    setError(null);
    const qty = Number.parseFloat(quantity);
    const price = Number.parseFloat(unitPrice);

    if (!buyingLegalEntity) {
      setError("Please select a buying legal entity.");
      return;
    }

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
          legalEntity: buyingLegalEntity,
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
            legalEntity: buyingLegalEntity,
            deliveryAddress: deliveryAddress || null,
          },
        });
      }
      router.back();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Could not save line.");
    }
  };

  if (detailQuery.isLoading || metadataQuery.isLoading || profileQuery.isLoading) {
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
        <OptionPicker
          label="Buying legal entity"
          value={buyingLegalEntity}
          options={buyingLegalEntityOptions}
          onChange={setBuyingLegalEntity}
        />

        <OptionPicker
          label="Category"
          value={category}
          options={metadataQuery.data?.categories ?? []}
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
