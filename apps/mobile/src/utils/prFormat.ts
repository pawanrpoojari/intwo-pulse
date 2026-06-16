import { PrWorkflowStatus } from "../api/types";
import type { IntwoTheme } from "../theme/tokens";

export const PR_STATUS_FILTERS: { label: string; value: string | undefined }[] = [
  { label: "All", value: undefined },
  { label: "Draft", value: "Draft" },
  { label: "Submitted", value: "Submitted" },
  { label: "In Review", value: "InReview" },
  { label: "Approved", value: "Approved" },
  { label: "Rejected", value: "Rejected" },
];

export function prStatusLabel(status: PrWorkflowStatus): string {
  switch (status) {
    case PrWorkflowStatus.Draft:
      return "Draft";
    case PrWorkflowStatus.Submitted:
      return "Submitted";
    case PrWorkflowStatus.InReview:
      return "In Review";
    case PrWorkflowStatus.Approved:
      return "Approved";
    case PrWorkflowStatus.Rejected:
      return "Rejected";
    default:
      return "Unknown";
  }
}

export function prStatusColors(
  status: PrWorkflowStatus,
  theme: IntwoTheme,
): { background: string; text: string } {
  switch (status) {
    case PrWorkflowStatus.Draft:
      return { background: theme.colors.backgroundAlt, text: theme.colors.textMuted };
    case PrWorkflowStatus.Submitted:
      return { background: `${theme.colors.accent}22`, text: theme.colors.accent };
    case PrWorkflowStatus.InReview:
      return { background: `${theme.colors.warning}22`, text: theme.colors.warning };
    case PrWorkflowStatus.Approved:
      return { background: `${theme.colors.success}22`, text: theme.colors.success };
    case PrWorkflowStatus.Rejected:
      return { background: `${theme.colors.danger}22`, text: theme.colors.danger };
    default:
      return { background: theme.colors.backgroundAlt, text: theme.colors.textMuted };
  }
}

export function formatMoney(amount: number, currency: string): string {
  try {
    return new Intl.NumberFormat(undefined, {
      style: "currency",
      currency,
      minimumFractionDigits: 2,
    }).format(amount);
  } catch {
    return `${currency} ${amount.toFixed(2)}`;
  }
}

export function formatDate(iso: string | null | undefined): string {
  if (!iso) {
    return "—";
  }
  const date = new Date(`${iso}T00:00:00`);
  return date.toLocaleDateString(undefined, {
    year: "numeric",
    month: "short",
    day: "numeric",
  });
}

export function metadataLabel(items: { code: string; name: string }[], code: string | null | undefined): string {
  if (!code) {
    return "—";
  }
  const match = items.find((item) => item.code === code || item.name === code);
  return match ? `${match.name} (${match.code})` : code;
}

export function isDraft(status: PrWorkflowStatus): boolean {
  return status === PrWorkflowStatus.Draft;
}
