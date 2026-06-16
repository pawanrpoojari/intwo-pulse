import {
  Button,
  Field,
  Input,
  MessageBar,
  MessageBarBody,
  Spinner,
  Switch,
  Title1,
  Body1,
  makeStyles,
} from "@fluentui/react-components";
import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import {
  useAdminConsentUrl,
  useCreateDynamicsConfig,
  useCustomers,
  useDynamicsConfigs,
  useUpdateDynamicsConfig,
} from "../api/hooks";
import { ConsentBadge } from "../components/StatusBadge";
import { Card, Section, useLayoutStyles } from "../components/layout";
import { tokens } from "../theme/tokens";

const useStyles = makeStyles({
  form: {
    display: "grid",
    gap: tokens.spacing.lg,
    marginTop: tokens.spacing.lg,
  },
  row: {
    display: "flex",
    gap: tokens.spacing.md,
    flexWrap: "wrap",
    alignItems: "center",
  },
  urlBox: {
    fontFamily: "monospace",
    fontSize: "13px",
    wordBreak: "break-all",
    padding: tokens.spacing.md,
    backgroundColor: tokens.color.backgroundAlt,
    borderRadius: tokens.radius.md,
    border: `1px solid ${tokens.color.border}`,
  },
});

export function DynamicsConfigPage() {
  const { customerId } = useParams<{ customerId: string }>();
  const styles = useStyles();
  const layout = useLayoutStyles();
  const { data: customers } = useCustomers();
  const customer = customers?.find((c) => c.customerId === customerId);
  const { data: configs, isLoading } = useDynamicsConfigs(customerId);
  const config = configs?.[0];

  const [entraTenantId, setEntraTenantId] = useState("");
  const [environmentUrl, setEnvironmentUrl] = useState("");
  const [defaultLegalEntity, setDefaultLegalEntity] = useState("");
  const [adminConsentGranted, setAdminConsentGranted] = useState(false);
  const [isActive, setIsActive] = useState(true);
  const [consentUrl, setConsentUrl] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  const createConfig = useCreateDynamicsConfig();
  const updateConfig = useUpdateDynamicsConfig();
  const getConsentUrl = useAdminConsentUrl();

  useEffect(() => {
    if (config) {
      setEntraTenantId(config.entraTenantId);
      setEnvironmentUrl(config.environmentUrl);
      setDefaultLegalEntity(config.defaultLegalEntity ?? "");
      setAdminConsentGranted(config.adminConsentGranted);
      setIsActive(config.isActive);
    }
  }, [config]);

  const handleSave = async () => {
    if (!customerId) return;
    if (config) {
      await updateConfig.mutateAsync({
        customerId,
        configId: config.configId,
        entraTenantId,
        environmentUrl,
        defaultLegalEntity: defaultLegalEntity || undefined,
        adminConsentGranted,
        isActive,
      });
      setMessage("Dynamics configuration updated.");
    } else {
      await createConfig.mutateAsync({
        customerId,
        entraTenantId,
        environmentUrl,
        defaultLegalEntity: defaultLegalEntity || undefined,
        isActive,
      });
      setMessage("Dynamics configuration created.");
    }
  };

  const handleGenerateConsent = async () => {
    if (!customerId) return;
    const result = await getConsentUrl.mutateAsync(customerId);
    setConsentUrl(result.url);
    setMessage(result.instructions);
  };

  const handleCopy = async () => {
    if (!consentUrl) return;
    await navigator.clipboard.writeText(consentUrl);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };

  if (isLoading) {
    return (
      <Section>
        <Spinner label="Loading configuration…" />
      </Section>
    );
  }

  return (
    <Section>
      <Link to="/admin/customers" style={{ color: tokens.color.accent, textDecoration: "none" }}>
        ← Customers
      </Link>
      <Title1 style={{ marginTop: tokens.spacing.md }}>
        Dynamics config — {customer?.name ?? "Customer"}
      </Title1>
      <Body1 style={{ color: tokens.color.textMuted, marginTop: tokens.spacing.sm }}>
        Connect this customer to their D365 F&SCM environment and manage admin consent.
      </Body1>

      {message && (
        <MessageBar intent="info" style={{ marginTop: tokens.spacing.lg }}>
          <MessageBarBody>{message}</MessageBarBody>
        </MessageBar>
      )}

      <Card className={styles.form}>
        <p className={layout.sectionLabel}>Environment</p>
        <Field label="Entra tenant ID" required>
          <Input value={entraTenantId} onChange={(_, d) => setEntraTenantId(d.value)} />
        </Field>
        <Field label="Environment URL" required hint="https://contoso.operations.dynamics.com">
          <Input value={environmentUrl} onChange={(_, d) => setEnvironmentUrl(d.value)} />
        </Field>
        <Field label="Default legal entity" hint="e.g. USMF">
          <Input value={defaultLegalEntity} onChange={(_, d) => setDefaultLegalEntity(d.value)} />
        </Field>
        {config && (
          <>
            <Field label="Admin consent granted">
              <Switch
                checked={adminConsentGranted}
                onChange={(_, d) => setAdminConsentGranted(d.checked)}
              />
            </Field>
            <ConsentBadge granted={adminConsentGranted} />
          </>
        )}
        <Field label="Configuration active">
          <Switch checked={isActive} onChange={(_, d) => setIsActive(d.checked)} />
        </Field>
        <Button
          appearance="primary"
          disabled={!entraTenantId || !environmentUrl || createConfig.isPending || updateConfig.isPending}
          onClick={() => void handleSave()}
        >
          Save configuration
        </Button>
      </Card>

      <Card className={styles.form} style={{ marginTop: tokens.spacing.lg }}>
        <p className={layout.sectionLabel}>Onboarding</p>
        <Title1 style={{ fontSize: "1.25rem" }}>Admin consent link</Title1>
        <Body1 style={{ color: tokens.color.textMuted }}>
          Generate a link for the customer's Global Administrator to grant Intwo Pulse API access to their tenant.
        </Body1>
        <div className={styles.row}>
          <Button
            appearance="primary"
            disabled={!config || getConsentUrl.isPending}
            onClick={() => void handleGenerateConsent()}
          >
            Generate admin consent link
          </Button>
          {consentUrl && (
            <Button appearance="secondary" onClick={() => void handleCopy()}>
              {copied ? "Copied!" : "Copy link"}
            </Button>
          )}
        </div>
        {consentUrl && <div className={styles.urlBox}>{consentUrl}</div>}
        {config && <ConsentBadge granted={config.adminConsentGranted} />}
      </Card>
    </Section>
  );
}

export function AdminConsentCallbackPage() {
  const layout = useLayoutStyles();
  const params = new URLSearchParams(window.location.search);
  const adminConsent = params.get("admin_consent");
  const tenant = params.get("tenant");

  return (
    <Section alt>
      <Card style={{ maxWidth: "560px", margin: "0 auto", textAlign: "center" }}>
        <p className={layout.sectionLabel}>Admin consent</p>
        <Title1>
          {adminConsent === "True" ? "Consent granted" : "Consent callback received"}
        </Title1>
        <Body1 style={{ marginTop: tokens.spacing.md, color: tokens.color.textMuted }}>
          {adminConsent === "True"
            ? "The customer's Global Admin has granted consent. Return to the portal and set Admin consent granted to Yes on the Dynamics config."
            : "Check the URL parameters or ask the customer to retry the consent flow."}
        </Body1>
        {tenant && (
          <Body1 style={{ marginTop: tokens.spacing.sm }}>
            Tenant: <code>{tenant}</code>
          </Body1>
        )}
        <Link to="/admin/customers" style={{ display: "inline-block", marginTop: tokens.spacing.lg, color: tokens.color.accent }}>
          Go to customers →
        </Link>
      </Card>
    </Section>
  );
}
