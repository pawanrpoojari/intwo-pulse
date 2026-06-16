import { Stack, useRouter } from "expo-router";
import { useMemo, useState } from "react";
import {
  FlatList,
  Pressable,
  RefreshControl,
  StyleSheet,
  Text,
  TextInput,
  View,
} from "react-native";
import { AccessDeniedError, PrWorkflowStatus } from "../../../src/api/types";
import { usePrMetadata, usePurchaseRequisitions } from "../../../src/api/hooks";
import { AppHero } from "../../../src/components/layout/AppHero";
import { Fab } from "../../../src/components/ui/Fab";
import { FilterChips } from "../../../src/components/ui/FilterChips";
import { ListRowSkeleton } from "../../../src/components/ui/Skeleton";
import { StatusPill } from "../../../src/components/ui/StatusPill";
import { useTheme } from "../../../src/theme/ThemeProvider";
import {
  formatDate,
  formatMoney,
  metadataLabel,
  PR_STATUS_FILTERS,
} from "../../../src/utils/prFormat";

export default function PurchaseRequisitionListScreen() {
  const theme = useTheme();
  const router = useRouter();
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState<string | undefined>(undefined);
  const [searchDraft, setSearchDraft] = useState("");

  const queryParams = useMemo(
    () => ({ search: search || undefined, status }),
    [search, status],
  );

  const listQuery = usePurchaseRequisitions(queryParams);
  const metadataQuery = usePrMetadata();

  const draftCount =
    listQuery.data?.filter((item) => item.workflowStatus === PrWorkflowStatus.Draft).length ?? 0;

  return (
    <>
      <Stack.Screen options={{ headerShown: false }} />
      <View style={[styles.container, { backgroundColor: theme.colors.backgroundAlt }]}>
        <AppHero
          compact
          title="Purchase Requisitions"
          subtitle={
            listQuery.isSuccess
              ? `${listQuery.data.length} total · ${draftCount} draft`
              : "Loading from Dynamics 365…"
          }
        />

        <View
          style={[
            styles.searchPanel,
            {
              backgroundColor: theme.colors.background,
              borderColor: theme.colors.border,
              borderRadius: theme.radius.lg,
              marginHorizontal: theme.spacing.md,
              marginTop: -12,
              shadowColor: theme.colors.cardShadow,
            },
          ]}
        >
          <TextInput
            value={searchDraft}
            onChangeText={setSearchDraft}
            onSubmitEditing={() => setSearch(searchDraft.trim())}
            placeholder="Search requisitions…"
            placeholderTextColor={theme.colors.textMuted}
            returnKeyType="search"
            style={[
              styles.search,
              {
                backgroundColor: theme.colors.backgroundAlt,
                borderColor: theme.colors.border,
                color: theme.colors.textPrimary,
                borderRadius: theme.radius.md,
              },
            ]}
          />
          <FilterChips chips={PR_STATUS_FILTERS} selected={status} onSelect={setStatus} />
        </View>

        {listQuery.isLoading && (
          <View style={{ paddingHorizontal: theme.spacing.md, marginTop: theme.spacing.md }}>
            <ListRowSkeleton />
            <ListRowSkeleton />
            <ListRowSkeleton />
          </View>
        )}

        {listQuery.isError && (
          <View style={{ padding: theme.spacing.lg }}>
            <Text style={{ color: theme.colors.danger, lineHeight: 22 }}>
              {listQuery.error instanceof AccessDeniedError
                ? listQuery.error.message
                : "Could not load requisitions. Pull down to try again."}
            </Text>
          </View>
        )}

        {listQuery.isSuccess && (
          <FlatList
            data={listQuery.data}
            keyExtractor={(item) => item.id}
            refreshControl={
              <RefreshControl
                refreshing={listQuery.isFetching && !listQuery.isLoading}
                onRefresh={() => void listQuery.refetch()}
                tintColor={theme.colors.accent}
              />
            }
            contentContainerStyle={{
              padding: theme.spacing.md,
              paddingBottom: 100,
            }}
            ListEmptyComponent={
              <View style={[styles.empty, { backgroundColor: theme.colors.background, borderRadius: theme.radius.lg }]}>
                <Text style={[styles.emptyTitle, { color: theme.colors.textPrimary }]}>
                  No requisitions yet
                </Text>
                <Text style={{ color: theme.colors.textMuted, textAlign: "center", lineHeight: 22 }}>
                  Tap New Requisition below to create your first purchase requisition.
                </Text>
              </View>
            }
            renderItem={({ item }) => (
              <Pressable
                accessibilityRole="button"
                onPress={() =>
                  router.push({
                    pathname: "/(app)/pr/[id]",
                    params: { id: item.id },
                  })
                }
                style={({ pressed }) => [
                  styles.row,
                  {
                    backgroundColor: theme.colors.background,
                    borderColor: theme.colors.border,
                    borderRadius: theme.radius.lg,
                    opacity: pressed ? 0.94 : 1,
                  },
                ]}
              >
                <View style={[styles.rowAccent, { backgroundColor: theme.colors.accent }]} />
                <View style={styles.rowBody}>
                  <View style={styles.rowHeader}>
                    <Text style={[styles.number, { color: theme.colors.textPrimary }]}>
                      {item.requisitionNumber}
                    </Text>
                    <StatusPill status={item.workflowStatus} />
                  </View>
                  <Text style={[styles.description, { color: theme.colors.textSecondary }]}>
                    {item.description ?? "No description"}
                  </Text>
                  <Text style={[styles.meta, { color: theme.colors.textMuted }]}>
                    {item.legalEntity}
                    {item.vendor
                      ? ` · ${metadataLabel(metadataQuery.data?.vendors ?? [], item.vendor)}`
                      : ""}
                  </Text>
                  <View style={styles.rowFooter}>
                    <Text style={{ color: theme.colors.textMuted, fontSize: 13 }}>
                      {formatDate(item.deliveryDate)}
                    </Text>
                    <Text style={[styles.amount, { color: theme.colors.accent }]}>
                      {formatMoney(item.totalAmount, item.currency)}
                    </Text>
                  </View>
                </View>
              </Pressable>
            )}
          />
        )}

        <Fab label="New Requisition" onPress={() => router.push("/(app)/pr/create")} />
      </View>
    </>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1 },
  searchPanel: {
    borderWidth: 1,
    padding: 14,
    gap: 10,
    zIndex: 2,
    elevation: 2,
    shadowOffset: { width: 0, height: 2 },
    shadowOpacity: 0.08,
    shadowRadius: 8,
  },
  search: {
    borderWidth: 1,
    paddingHorizontal: 14,
    paddingVertical: 12,
    fontSize: 16,
  },
  row: {
    borderWidth: 1,
    marginBottom: 12,
    flexDirection: "row",
    overflow: "hidden",
  },
  rowAccent: { width: 4 },
  rowBody: { flex: 1, padding: 16 },
  rowHeader: {
    flexDirection: "row",
    justifyContent: "space-between",
    alignItems: "center",
    gap: 8,
  },
  number: { fontSize: 17, fontWeight: "700", flex: 1 },
  description: { fontSize: 15, marginTop: 8, lineHeight: 21 },
  meta: { fontSize: 13, marginTop: 6 },
  rowFooter: {
    flexDirection: "row",
    justifyContent: "space-between",
    alignItems: "center",
    marginTop: 12,
  },
  amount: { fontSize: 16, fontWeight: "700" },
  empty: {
    padding: 28,
    marginTop: 16,
    alignItems: "center",
  },
  emptyTitle: {
    fontSize: 18,
    fontWeight: "700",
    marginBottom: 8,
  },
});
