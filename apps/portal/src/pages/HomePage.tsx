import { Button, makeStyles } from "@fluentui/react-components";
import { useAuthActions } from "../auth/acquireToken";
import { useIsAuthenticated } from "@azure/msal-react";
import { Link } from "react-router-dom";
import { Section, useLayoutStyles } from "../components/layout";
import { ServiceIcon } from "../components/AppShell";
import { tokens } from "../theme/tokens";

const useHeroStyles = makeStyles({
  hero: {
    position: "relative",
    overflow: "hidden",
    background: `linear-gradient(135deg, ${tokens.color.accentGradientStart} 0%, ${tokens.color.accentGradientEnd} 100%)`,
    color: tokens.color.white,
    paddingTop: "80px",
    paddingBottom: "80px",
  },
  blob: {
    position: "absolute",
    width: "400px",
    height: "400px",
    borderRadius: "50%",
    background: "rgba(255,255,255,0.08)",
    top: "-100px",
    right: "-80px",
  },
  blob2: {
    position: "absolute",
    width: "300px",
    height: "300px",
    borderRadius: "50%",
    background: "rgba(255,255,255,0.06)",
    bottom: "-80px",
    left: "-60px",
  },
  content: {
    position: "relative",
    zIndex: 1,
  },
  headline: {
    fontSize: "3rem",
    fontWeight: tokens.font.headlineWeight,
    lineHeight: 1.15,
    marginBottom: tokens.spacing.md,
    maxWidth: "720px",
  },
  sub: {
    fontSize: "1.25rem",
    lineHeight: 1.6,
    opacity: 0.92,
    maxWidth: "560px",
    marginBottom: tokens.spacing.xl,
  },
  ctaRow: {
    display: "flex",
    gap: tokens.spacing.md,
    flexWrap: "wrap",
  },
  ctaPrimary: {
    backgroundColor: tokens.color.white,
    color: tokens.color.accent,
    fontWeight: tokens.font.labelWeight,
  },
});

const services = [
  {
    type: "cloud" as const,
    title: "Cloud-native platform",
    description:
      "Extend Dynamics 365 F&SCM to mobile with a secure, multi-tenant SaaS backbone built on Azure.",
  },
  {
    type: "security" as const,
    title: "Enterprise security",
    description:
      "Microsoft Entra sign-in, On-Behalf-Of token exchange, and per-customer tenant isolation by design.",
  },
  {
    type: "apps" as const,
    title: "Purchase Requisitions",
    description:
      "Approve, create, and track purchase requisitions live from Dynamics — starting with the mobile app.",
  },
  {
    type: "workplace" as const,
    title: "Administration portal",
    description:
      "Onboard customers, manage users, configure Dynamics environments, and control feature access.",
  },
];

const useGridStyles = makeStyles({
  grid: {
    display: "grid",
    gridTemplateColumns: "repeat(auto-fit, minmax(260px, 1fr))",
    gap: tokens.spacing.lg,
    marginTop: tokens.spacing.xl,
  },
  card: {
    display: "flex",
    flexDirection: "column",
    gap: tokens.spacing.md,
    height: "100%",
  },
  iconWrap: {
    width: "56px",
    height: "56px",
    borderRadius: tokens.radius.md,
    backgroundColor: tokens.color.backgroundAlt,
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
  },
  title: {
    fontSize: "1.125rem",
    fontWeight: tokens.font.headlineWeight,
    color: tokens.color.textPrimary,
  },
  body: {
    color: tokens.color.textSecondary,
    lineHeight: 1.6,
    flex: 1,
  },
  link: {
    color: tokens.color.accent,
    fontWeight: tokens.font.labelWeight,
    textDecoration: "none",
    ":hover": { textDecoration: "underline" },
  },
});

export function HomePage() {
  const hero = useHeroStyles();
  const grid = useGridStyles();
  const layout = useLayoutStyles();
  const isAuthenticated = useIsAuthenticated();
  const { signIn } = useAuthActions();

  return (
    <>
      <section className={hero.hero}>
        <div className={hero.blob} />
        <div className={hero.blob2} />
        <Section>
          <div className={hero.content}>
            <p className={layout.sectionLabel} style={{ color: "rgba(255,255,255,0.8)" }}>
              Intwo Pulse
            </p>
            <h1 className={hero.headline}>
              Modern cloud administration for Dynamics 365
            </h1>
            <p className={hero.sub}>
              Manage users, customers, and Dynamics environments from one trusted
              corporate portal — secure, scalable, and Microsoft-native.
            </p>
            <div className={hero.ctaRow}>
              {isAuthenticated ? (
                <Link to="/admin/users">
                  <Button appearance="primary" className={hero.ctaPrimary}>
                    Open admin console
                  </Button>
                </Link>
              ) : (
                <Button
                  appearance="primary"
                  className={hero.ctaPrimary}
                  onClick={() => void signIn()}
                >
                  Sign in with Microsoft
                </Button>
              )}
            </div>
          </div>
        </Section>
      </section>

      <Section alt>
        <p className={layout.sectionLabel}>Platform capabilities</p>
        <h2 className={layout.headline}>Built for enterprise cloud operations</h2>
        <p className={layout.subheadline}>
          Everything you need to onboard customers and govern access to Intwo Pulse
          modules — with clarity and control.
        </p>
        <div className={grid.grid}>
          {services.map((s) => (
            <div key={s.title} className={grid.card} style={{ background: tokens.color.background, borderRadius: tokens.radius.lg, padding: tokens.spacing.lg, boxShadow: tokens.color.cardShadow, border: `1px solid ${tokens.color.border}` }}>
              <div className={grid.iconWrap}>
                <ServiceIcon type={s.type} />
              </div>
              <h3 className={grid.title}>{s.title}</h3>
              <p className={grid.body}>{s.description}</p>
              <Link to={isAuthenticated ? "/admin/users" : "/"} className={grid.link}>
                Learn more →
              </Link>
            </div>
          ))}
        </div>
      </Section>
    </>
  );
}
