import {
  Button,
  Dropdown,
  Field,
  Input,
  Option,
  Spinner,
  Switch,
  Title1,
  Body1,
  makeStyles,
  MessageBar,
  MessageBarBody,
} from "@fluentui/react-components";
import { useEffect, useMemo, useState } from "react";
import { Link, useParams } from "react-router-dom";
import {
  useAssignCustomer,
  useCustomers,
  useDynamicsConfigs,
  useSetFeatures,
  useSetLegalEntities,
  useUser,
} from "../api/hooks";
import { StatusBadge } from "../components/StatusBadge";
import { Card, Section, useLayoutStyles } from "../components/layout";
import { tokens } from "../theme/tokens";

const useStyles = makeStyles({
  grid: {
    display: "grid",
    gap: tokens.spacing.lg,
    marginTop: tokens.spacing.lg,
  },
  row: {
    display: "flex",
    gap: tokens.spacing.md,
    flexWrap: "wrap",
    alignItems: "flex-end",
  },
  legalGrid: {
    display: "flex",
    flexWrap: "wrap",
    gap: tokens.spacing.sm,
  },
  legalChip: {
    padding: `${tokens.spacing.xs} ${tokens.spacing.md}`,
    borderRadius: tokens.radius.pill,
    border: `1px solid ${tokens.color.border}`,
    cursor: "pointer",
    userSelect: "none",
  },
  legalSelected: {
    backgroundColor: tokens.color.accent,
    color: tokens.color.white,
    borderTopColor: tokens.color.accent,
    borderRightColor: tokens.color.accent,
    borderBottomColor: tokens.color.accent,
    borderLeftColor: tokens.color.accent,
  },
});

export function UserDetailPage() {
  const { userId } = useParams<{ userId: string }>();
  const styles = useStyles();
  const layout = useLayoutStyles();
  const { data: user, isLoading } = useUser(userId);
  const { data: customers } = useCustomers();

  const [customerId, setCustomerId] = useState("");
  const [legalEntities, setLegalEntities] = useState<string[]>([]);
  const [prEnabled, setPrEnabled] = useState(false);
  const [saved, setSaved] = useState<string | null>(null);

  const { data: dynamicsConfigs } = useDynamicsConfigs(customerId || undefined);
  const assignCustomer = useAssignCustomer();
  const setLegalEntitiesMutation = useSetLegalEntities();
  const setFeatures = useSetFeatures();

  const suggestedLegalEntities = useMemo(() => {
    const fromConfig = dynamicsConfigs?.[0]?.defaultLegalEntity;
    const base = new Set(legalEntities);
    if (fromConfig) base.add(fromConfig);
    return Array.from(base);
  }, [dynamicsConfigs, legalEntities]);

  useEffect(() => {
    if (user?.customerId) {
      setCustomerId(user.customerId);
    }
    if (user?.legalEntities) {
      setLegalEntities(user.legalEntities);
    }
    const pr = user?.features?.find((f) => f.featureKey === "purchase-requisitions");
    if (pr) {
      setPrEnabled(pr.isEnabled);
    }
  }, [user]);

  const toggleLegalEntity = (le: string) => {
    setLegalEntities((prev) =>
      prev.includes(le) ? prev.filter((x) => x !== le) : [...prev, le],
    );
  };

  const handleAssignCustomer = async () => {
    if (!userId || !customerId) return;
    await assignCustomer.mutateAsync({ userId, customerId });
    setSaved("Customer assigned.");
  };

  const handleSaveLegalEntities = async () => {
    if (!userId) return;
    await setLegalEntitiesMutation.mutateAsync({ userId, legalEntities });
    setSaved("Legal entities updated.");
  };

  const handleSaveFeatures = async () => {
    if (!userId) return;
    await setFeatures.mutateAsync({
      userId,
      features: [{ featureKey: "purchase-requisitions", isEnabled: prEnabled }],
    });
    setSaved("Feature flags updated.");
  };

  if (isLoading) {
    return (
      <Section>
        <Spinner label="Loading user…" />
      </Section>
    );
  }

  if (!user) {
    return (
      <Section>
        <Body1>User not found.</Body1>
        <Link to="/admin/users">← Back to users</Link>
      </Section>
    );
  }

  return (
    <Section>
      <Link to="/admin/users" style={{ color: tokens.color.accent, textDecoration: "none" }}>
        ← Users
      </Link>
      <Title1 style={{ marginTop: tokens.spacing.md }}>{user.email}</Title1>
      <div style={{ display: "flex", gap: tokens.spacing.sm, alignItems: "center", marginTop: tokens.spacing.sm }}>
        <StatusBadge status={user.status} />
        {user.displayName && <Body1>{user.displayName}</Body1>}
      </div>

      {saved && (
        <MessageBar intent="success" style={{ marginTop: tokens.spacing.lg }}>
          <MessageBarBody>{saved}</MessageBarBody>
        </MessageBar>
      )}

      <div className={styles.grid}>
        <Card>
          <p className={layout.sectionLabel}>Organization</p>
          <Title1 style={{ fontSize: "1.25rem" }}>Assign customer</Title1>
          <div className={styles.row}>
            <Field label="Customer" style={{ minWidth: "280px" }}>
              <Dropdown
                placeholder="Select a customer"
                value={customers?.find((c) => c.customerId === customerId)?.name ?? ""}
                selectedOptions={customerId ? [customerId] : []}
                onOptionSelect={(_, data) => setCustomerId(data.optionValue ?? "")}
              >
                {(customers ?? []).map((c) => (
                  <Option key={c.customerId} value={c.customerId}>
                    {c.name}
                  </Option>
                ))}
              </Dropdown>
            </Field>
            <Button
              appearance="primary"
              disabled={!customerId || assignCustomer.isPending}
              onClick={() => void handleAssignCustomer()}
            >
              Save assignment
            </Button>
          </div>
        </Card>

        <Card>
          <p className={layout.sectionLabel}>Entitlements</p>
          <Title1 style={{ fontSize: "1.25rem" }}>Legal entities</Title1>
          <Body1 style={{ marginBottom: tokens.spacing.md, color: tokens.color.textMuted }}>
            Click to toggle. Use the customer's default legal entity from Dynamics config, or type custom codes below.
          </Body1>
          <div className={styles.legalGrid}>
            {suggestedLegalEntities.map((le) => (
              <span
                key={le}
                className={`${styles.legalChip} ${legalEntities.includes(le) ? styles.legalSelected : ""}`}
                onClick={() => toggleLegalEntity(le)}
              >
                {le}
              </span>
            ))}
          </div>
          <Field label="Add legal entity code" style={{ marginTop: tokens.spacing.md, maxWidth: "240px" }}>
            <Input
              placeholder="e.g. USMF"
              onKeyDown={(e) => {
                if (e.key === "Enter") {
                  const value = (e.target as HTMLInputElement).value.trim().toUpperCase();
                  if (value && !legalEntities.includes(value)) {
                    setLegalEntities((prev) => [...prev, value]);
                    (e.target as HTMLInputElement).value = "";
                  }
                }
              }}
            />
          </Field>
          <Button
            appearance="primary"
            style={{ marginTop: tokens.spacing.md }}
            disabled={setLegalEntitiesMutation.isPending}
            onClick={() => void handleSaveLegalEntities()}
          >
            Save legal entities
          </Button>
        </Card>

        <Card>
          <p className={layout.sectionLabel}>Features</p>
          <Title1 style={{ fontSize: "1.25rem" }}>Module access</Title1>
          <div style={{ display: "flex", alignItems: "center", gap: tokens.spacing.md, marginTop: tokens.spacing.md }}>
            <Switch
              checked={prEnabled}
              onChange={(_, data) => setPrEnabled(data.checked)}
              label="Purchase Requisitions"
            />
          </div>
          <Button
            appearance="primary"
            style={{ marginTop: tokens.spacing.lg }}
            disabled={setFeatures.isPending}
            onClick={() => void handleSaveFeatures()}
          >
            Save features
          </Button>
        </Card>
      </div>
    </Section>
  );
}
