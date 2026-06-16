import {
  Button,
  makeStyles,
  mergeClasses,
  Toolbar,
  ToolbarButton,
} from "@fluentui/react-components";
import {
  BuildingMultipleRegular,
  CloudRegular,
  PeopleRegular,
  SettingsRegular,
} from "@fluentui/react-icons";
import { Link, useLocation } from "react-router-dom";
import { useAuthActions } from "../auth/acquireToken";
import { useIsAuthenticated } from "@azure/msal-react";
import { tokens } from "../theme/tokens";

const useStyles = makeStyles({
  bar: {
    height: tokens.layout.navHeight,
    backgroundColor: tokens.color.background,
    borderBottom: `1px solid ${tokens.color.border}`,
    display: "flex",
    alignItems: "center",
    paddingLeft: tokens.spacing.lg,
    paddingRight: tokens.spacing.lg,
    position: "sticky",
    top: 0,
    zIndex: 100,
  },
  inner: {
    maxWidth: tokens.layout.maxWidth,
    width: "100%",
    margin: "0 auto",
    display: "flex",
    alignItems: "center",
    justifyContent: "space-between",
    gap: tokens.spacing.lg,
  },
  brand: {
    display: "flex",
    alignItems: "center",
    gap: tokens.spacing.sm,
    textDecoration: "none",
    color: tokens.color.textPrimary,
    fontWeight: tokens.font.headlineWeight,
    fontSize: "1.125rem",
  },
  logo: {
    width: "32px",
    height: "32px",
    borderRadius: tokens.radius.sm,
    background: `linear-gradient(135deg, ${tokens.color.accentGradientStart}, ${tokens.color.accentGradientEnd})`,
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
    color: tokens.color.white,
    fontWeight: "700",
    fontSize: "14px",
  },
  nav: {
    display: "flex",
    gap: tokens.spacing.xs,
    flex: 1,
    justifyContent: "center",
  },
  navLink: {
    textDecoration: "none",
  },
  navActive: {
    backgroundColor: tokens.color.backgroundAlt,
  },
  actions: {
    display: "flex",
    gap: tokens.spacing.sm,
  },
});

const adminLinks = [
  { to: "/admin/users", label: "Users", icon: <PeopleRegular /> },
  { to: "/admin/customers", label: "Customers", icon: <BuildingMultipleRegular /> },
];

export function AppShell({ children }: { children: React.ReactNode }) {
  const styles = useStyles();
  const location = useLocation();
  const isAuthenticated = useIsAuthenticated();
  const { signIn, signOut } = useAuthActions();

  return (
    <div>
      <header className={styles.bar}>
        <div className={styles.inner}>
          <Link to="/" className={styles.brand}>
            <span className={styles.logo}>IP</span>
            Intwo Pulse
          </Link>

          {isAuthenticated && (
            <nav className={styles.nav}>
              {adminLinks.map((link) => (
                <Link key={link.to} to={link.to} className={styles.navLink}>
                  <ToolbarButton
                    icon={link.icon}
                    className={mergeClasses(
                      location.pathname.startsWith(link.to) && styles.navActive,
                    )}
                  >
                    {link.label}
                  </ToolbarButton>
                </Link>
              ))}
            </nav>
          )}

          <div className={styles.actions}>
            {isAuthenticated ? (
              <Button appearance="secondary" onClick={() => void signOut()}>
                Sign out
              </Button>
            ) : (
              <Button appearance="primary" onClick={() => void signIn()}>
                Sign in with Microsoft
              </Button>
            )}
          </div>
        </div>
      </header>
      <main>{children}</main>
    </div>
  );
}

export function ServiceIcon({ type }: { type: "cloud" | "security" | "apps" | "workplace" }) {
  const map = {
    cloud: CloudRegular,
    security: SettingsRegular,
    apps: BuildingMultipleRegular,
    workplace: PeopleRegular,
  };
  const Icon = map[type];
  return <Icon fontSize={32} color={tokens.color.accent} />;
}
