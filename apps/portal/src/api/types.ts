export enum UserStatus {
  Pending = 0,
  Approved = 1,
  Disabled = 2,
  Rejected = 3,
}

export const userStatusLabels: Record<UserStatus, string> = {
  [UserStatus.Pending]: "Pending",
  [UserStatus.Approved]: "Approved",
  [UserStatus.Disabled]: "Disabled",
  [UserStatus.Rejected]: "Rejected",
};

export interface UserProfile {
  userId: string;
  email: string;
  displayName: string | null;
  status: UserStatus;
  isIntwoAdmin: boolean;
  customerId: string | null;
  customerName: string | null;
  legalEntities: string[];
  features: FeatureFlag[];
}

export interface FeatureFlag {
  featureKey: string;
  isEnabled: boolean;
}

export interface UserSummary {
  userId: string;
  email: string;
  displayName: string | null;
  status: UserStatus;
  isIntwoAdmin: boolean;
  customerId: string | null;
  customerName: string | null;
  createdUtc: string;
  approvedUtc: string | null;
}

export interface Customer {
  customerId: string;
  name: string;
  isActive: boolean;
  createdUtc: string;
  modifiedUtc: string;
}

export interface CustomerDynamicsConfig {
  configId: string;
  customerId: string;
  entraTenantId: string;
  environmentUrl: string;
  defaultLegalEntity: string | null;
  adminConsentGranted: boolean;
  isActive: boolean;
  createdUtc: string;
}

export interface AdminConsentUrl {
  url: string;
  entraTenantId: string;
  instructions: string;
}

export interface ApiProblem {
  title?: string;
  detail?: string;
  status?: number;
}
