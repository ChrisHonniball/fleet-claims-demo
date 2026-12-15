import { ClaimDetail, ClaimSummary, Driver, Vehicle, Vendor } from '../app/core/models';

export const vehicle: Vehicle = {
  id: 1,
  unitNumber: 'FR-101',
  description: '2023 Ford Transit 250 Cargo Van',
  vin: '1FTBR1C80PKA10231',
  licensePlate: 'JNP4412',
};

export const driver: Driver = {
  id: 1,
  fullName: 'Marcus Delgado',
  email: 'marcus.delgado@northcoastfreight.example',
  phone: '216-555-0114',
};

export const vendors: Vendor[] = [
  {
    id: 1,
    name: 'Lakeshore Collision & Frame',
    city: 'Cleveland',
    phone: '216-555-0301',
    specialty: 'Collision and frame straightening',
  },
  {
    id: 2,
    name: 'Parma Fleet Body Works',
    city: 'Parma',
    phone: '440-555-0322',
    specialty: 'Cargo vans and light trucks',
  },
];

export function makeSummary(overrides: Partial<ClaimSummary> = {}): ClaimSummary {
  return {
    id: 1,
    claimNumber: 'CLM-2026-00001',
    status: 'Reported',
    incidentDate: '2026-12-10T14:00:00Z',
    reportedAt: '2026-12-10T17:00:00Z',
    location: 'I-90 EB at E 55th St, Cleveland',
    estimatedCost: 2500,
    atFault: false,
    vehicle,
    driver,
    vendor: null,
    ...overrides,
  };
}

export function makeDetail(overrides: Partial<ClaimDetail> = {}): ClaimDetail {
  return {
    ...makeSummary(),
    description: 'Rear-ended while stopped in traffic.',
    policeReportNumber: 'CLE-26-004417',
    timeline: [
      {
        status: 'Reported',
        occurredAt: '2026-12-10T17:00:00Z',
        note: 'Accident reported by driver.',
      },
    ],
    nextStatuses: ['Assigned'],
    ...overrides,
  };
}
