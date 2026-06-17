import { makeStyles, mergeClasses, shorthands, tokens as fluentTokens } from "@fluentui/react-components";
import { tokens } from "../theme/tokens";

export const useLayoutStyles = makeStyles({
  page: {
    minHeight: "100vh",
    backgroundColor: tokens.color.background,
    fontFamily: tokens.font.family,
    color: tokens.color.textPrimary,
  },
  section: {
    paddingTop: tokens.spacing.section,
    paddingBottom: tokens.spacing.section,
    paddingLeft: tokens.spacing.lg,
    paddingRight: tokens.spacing.lg,
  },
  sectionAlt: {
    backgroundColor: tokens.color.backgroundAlt,
  },
  container: {
    maxWidth: tokens.layout.maxWidth,
    marginLeft: "auto",
    marginRight: "auto",
  },
  card: {
    backgroundColor: tokens.color.background,
    ...shorthands.borderRadius(tokens.radius.lg),
    boxShadow: tokens.color.cardShadow,
    ...shorthands.border("1px", "solid", tokens.color.border),
    padding: tokens.spacing.lg,
  },
  sectionLabel: {
    textTransform: "uppercase",
    letterSpacing: "0.08em",
    fontSize: "12px",
    fontWeight: tokens.font.labelWeight,
    color: tokens.color.textMuted,
    marginBottom: tokens.spacing.sm,
  },
  headline: {
    fontSize: "2.5rem",
    fontWeight: tokens.font.headlineWeight,
    lineHeight: 1.2,
    color: tokens.color.textPrimary,
    marginBottom: tokens.spacing.md,
  },
  subheadline: {
    fontSize: "1.125rem",
    lineHeight: 1.6,
    color: tokens.color.textSecondary,
    maxWidth: "640px",
  },
});

export function Section({
  alt = false,
  className,
  children,
}: {
  alt?: boolean;
  className?: string;
  children: React.ReactNode;
}) {
  const styles = useLayoutStyles();
  return (
    <section className={mergeClasses(styles.section, alt && styles.sectionAlt, className)}>
      <div className={styles.container}>{children}</div>
    </section>
  );
}

export function Card({
  className,
  style,
  children,
}: {
  className?: string;
  style?: React.CSSProperties;
  children: React.ReactNode;
}) {
  const styles = useLayoutStyles();
  return (
    <div className={mergeClasses(styles.card, className)} style={style}>
      {children}
    </div>
  );
}

export { fluentTokens };
