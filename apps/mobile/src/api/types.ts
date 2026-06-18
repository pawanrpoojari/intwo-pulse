export enum UserStatus {
  Pending = 0,
  Approved = 1,
  Disabled = 2,
  Rejected = 3,
}

export enum PrWorkflowStatus {
  Draft = 0,
  Submitted = 1,
  InReview = 2,
  Approved = 3,
  Rejected = 4,
}

export interface UserProfile {
  userId: string;
  email: string;
  displayName: string | null;
  status: UserStatus;
  isIntwoAdmin: boolean;
  customerId: string | null;
  customerName: string | null;
  legalEntities: string[];
  features: { featureKey: string; isEnabled: boolean }[];
}

export interface PurchaseRequisitionSummary {
  id: string;
  requisitionNumber: string;
  requester: string;
  legalEntity: string;
  workflowStatus: PrWorkflowStatus;
  totalAmount: number;
  currency: string;
  deliveryDate: string | null;
  description: string | null;
  vendor: string | null;
}

export interface FinancialDimensions {
  costCenter: string | null;
  department: string | null;
  project: string | null;
}

export interface PurchaseRequisitionLine {
  id: string;
  lineNumber: number;
  category: string;
  description: string;
  quantity: number;
  unit: string;
  unitPrice: number;
  amount: number;
  vendor: string | null;
  deliveryAddress: string | null;
  buyingLegalEntity: string | null;
  financialDimensions: FinancialDimensions | null;
}

export interface PurchaseRequisition {
  id: string;
  requisitionNumber: string;
  requester: string;
  legalEntity: string;
  currency: string;
  deliveryDate: string | null;
  justification: string | null;
  workflowStatus: PrWorkflowStatus;
  totalAmount: number;
  notes: string | null;
  lines: PurchaseRequisitionLine[];
}

export interface CreatePurchaseRequisitionRequest {
  legalEntity?: string | null;
  currency: string;
  deliveryDate: string | null;
  justification: string | null;
  notes: string | null;
}

export interface UpdatePurchaseRequisitionRequest {
  legalEntity?: string | null;
  currency?: string | null;
  deliveryDate?: string | null;
  justification?: string | null;
  notes?: string | null;
}

export interface CreatePurchaseRequisitionLineRequest {
  category: string;
  description: string;
  quantity: number;
  unit: string;
  unitPrice: number;
  legalEntity?: string | null;
  vendor?: string | null;
  deliveryAddress?: string | null;
  financialDimensions?: FinancialDimensions | null;
}

export interface UpdatePurchaseRequisitionLineRequest {
  category?: string | null;
  description?: string | null;
  quantity?: number | null;
  unit?: string | null;
  unitPrice?: number | null;
  legalEntity?: string | null;
  vendor?: string | null;
  deliveryAddress?: string | null;
  financialDimensions?: FinancialDimensions | null;
}

export interface WorkflowActionResult {
  requisitionId: string;
  workflowInstanceId: string | null;
  workflowStatus: PrWorkflowStatus;
  message: string;
}

export interface MetadataItem {
  code: string;
  name: string;
}

export interface ApiProblem {
  title?: string;
  detail?: string;
  status?: number;
}

export class AccessDeniedError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "AccessDeniedError";
  }
}

export class ApiError extends Error {
  constructor(
    message: string,
    readonly status: number,
    readonly problem?: ApiProblem,
  ) {
    super(message);
    this.name = "ApiError";
  }
}
