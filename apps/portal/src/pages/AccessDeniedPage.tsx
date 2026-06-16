import { Button, makeStyles, Spinner, Title1, Body1 } from "@fluentui/react-components";
import { useNavigate } from "react-router-dom";
import { useAuthActions } from "../auth/acquireToken";
import { Section, Card } from "../components/layout";
import { tokens } from "../theme/tokens";

const useStyles = makeStyles({
  wrap: {
    minHeight: "60vh",
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
  },
  card: {
    maxWidth: "480px",
    textAlign: "center",
    display: "flex",
    flexDirection: "column",
    gap: tokens.spacing.lg,
    alignItems: "center",
  },
});

export function AccessDeniedPage() {
  const styles = useStyles();
  const { signOut } = useAuthActions();
  const navigate = useNavigate();

  return (
    <Section>
      <div className={styles.wrap}>
        <Card className={styles.card}>
          <Title1>Access denied</Title1>
          <Body1>
            This portal is restricted to Intwo administrators. Your account is
            signed in but does not have admin privileges.
          </Body1>
          <Body1 style={{ color: tokens.color.textMuted }}>
            Ask an existing Intwo admin to set <strong>IsIntwoAdmin = 1</strong> on
            your user record in the database, then sign in again.
          </Body1>
          <Button appearance="primary" onClick={() => void signOut()}>
            Sign out
          </Button>
          <Button appearance="subtle" onClick={() => navigate("/")}>
            Back to home
          </Button>
        </Card>
      </div>
    </Section>
  );
}

export function LoadingPage() {
  return (
    <Section>
      <div style={{ display: "flex", justifyContent: "center", padding: tokens.spacing.xxl }}>
        <Spinner size="large" label="Loading…" />
      </div>
    </Section>
  );
}
