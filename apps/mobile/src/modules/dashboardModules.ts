export const ADMIN_CONTACT_EMAIL = "support@intwo.cloud";

export interface DashboardModule {
  id: string;
  title: string;
  description: string;
  route?: string;
  enabled: boolean;
}

export const currentModules: DashboardModule[] = [
  {
    id: "purchase-requisitions",
    title: "Purchase Requisitions",
    description: "View and manage purchase requisitions from Dynamics 365.",
    route: "/(app)/pr",
    enabled: true,
  },
];

export const futureModules: DashboardModule[] = [
  {
    id: "purchase-orders",
    title: "Purchase Orders",
    description: "Track PO status, receipts, and vendor confirmations.",
    enabled: false,
  },
  {
    id: "expense-management",
    title: "Expense Management",
    description: "Submit and approve employee expenses on the go.",
    enabled: false,
  },
  {
    id: "workflow-approvals",
    title: "Workflow Approvals",
    description: "Approve pending workflow items from your inbox.",
    enabled: false,
  },
  {
    id: "vendor-approvals",
    title: "Vendor Approvals",
    description: "Review and approve new vendor requests.",
    enabled: false,
  },
  {
    id: "inventory-requests",
    title: "Inventory Requests",
    description: "Request stock transfers and inventory adjustments.",
    enabled: false,
  },
  {
    id: "kpi-dashboard",
    title: "KPI Dashboard",
    description: "Monitor key procurement and supply chain metrics.",
    enabled: false,
  },
  {
    id: "notifications",
    title: "Notifications",
    description: "Stay on top of alerts and action items.",
    enabled: false,
  },
];
