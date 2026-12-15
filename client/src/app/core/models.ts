export const CLAIM_STATUSES = [
  'Reported',
  'Assigned',
  'InRepair',
  'Subrogation',
  'Closed',
] as const;

export type ClaimStatus = (typeof CLAIM_STATUSES)[number];

export const STATUS_LABELS: Record<ClaimStatus, string> = {
  Reported: 'Reported',
  Assigned: 'Assigned',
  InRepair: 'In Repair',
  Subrogation: 'Subrogation',
  Closed: 'Closed',
};

export interface Vehicle {
  id: number;
  unitNumber: string;
  description: string;
  vin: string;
  licensePlate: string;
}

export interface Driver {
  id: number;
  fullName: string;
  email: string;
  phone: string;
}

export interface Vendor {
  id: number;
  name: string;
  city: string;
  phone: string;
  specialty: string;
}

export interface ClaimSummary {
  id: number;
  claimNumber: string;
  status: ClaimStatus;
  incidentDate: string;
  reportedAt: string;
  location: string;
  estimatedCost: number;
  atFault: boolean;
  vehicle: Vehicle;
  driver: Driver;
  vendor: Vendor | null;
}

export interface TimelineEntry {
  status: ClaimStatus;
  occurredAt: string;
  note: string | null;
}

export interface ClaimDetail extends ClaimSummary {
  description: string;
  policeReportNumber: string | null;
  timeline: TimelineEntry[];
  nextStatuses: ClaimStatus[];
}

export interface CreateClaimRequest {
  vehicleId: number;
  driverId: number;
  incidentDate: string;
  location: string;
  description: string;
  estimatedCost: number;
  atFault: boolean;
  policeReportNumber: string | null;
}
