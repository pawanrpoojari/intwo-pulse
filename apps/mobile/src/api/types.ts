export enum UserStatus {
  Pending = 0,
  Approved = 1,
  Disabled = 2,
  Rejected = 3,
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
