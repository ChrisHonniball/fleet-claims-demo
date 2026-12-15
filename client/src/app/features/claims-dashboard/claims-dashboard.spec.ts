import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { makeSummary } from '../../../testing/fixtures';
import { ClaimsApi } from '../../core/claims-api';
import { ClaimSummary } from '../../core/models';
import { ClaimsDashboard } from './claims-dashboard';

const claims: ClaimSummary[] = [
  makeSummary({ id: 1, claimNumber: 'CLM-2026-00001', status: 'Reported', estimatedCost: 1000 }),
  makeSummary({ id: 2, claimNumber: 'CLM-2026-00002', status: 'InRepair', estimatedCost: 2000 }),
  makeSummary({ id: 3, claimNumber: 'CLM-2026-00003', status: 'InRepair', estimatedCost: 3000 }),
  makeSummary({ id: 4, claimNumber: 'CLM-2026-00004', status: 'Closed', estimatedCost: 9000 }),
];

async function render(list: () => ReturnType<ClaimsApi['list']>, status?: string) {
  TestBed.configureTestingModule({
    providers: [provideRouter([]), { provide: ClaimsApi, useValue: { list } }],
  });
  const fixture = TestBed.createComponent(ClaimsDashboard);
  if (status) {
    fixture.componentRef.setInput('status', status);
  }
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

const rows = (el: HTMLElement) => Array.from(el.querySelectorAll('section ul > li'));

describe('ClaimsDashboard', () => {
  it('shows every claim as a row when no filter is set', async () => {
    const el = await render(() => of(claims));

    expect(rows(el)).toHaveLength(4);
    expect(rows(el)[0].textContent).toContain('CLM-2026-00001');
  });

  it('filters rows by the status query parameter', async () => {
    const el = await render(() => of(claims), 'InRepair');

    expect(rows(el)).toHaveLength(2);
    expect(rows(el).every((row) => row.textContent?.includes('In Repair'))).toBe(true);
  });

  it('ignores an unknown status value', async () => {
    const el = await render(() => of(claims), 'Bogus');

    expect(rows(el)).toHaveLength(4);
  });

  it('shows a count on every status filter', async () => {
    const el = await render(() => of(claims));

    const chips = Array.from(el.querySelectorAll('nav a')).map((a) =>
      a.textContent?.replace(/\s+/g, ' ').trim(),
    );
    expect(chips).toEqual([
      'All 4',
      'Reported 1',
      'Assigned 0',
      'In Repair 2',
      'Subrogation 0',
      'Closed 1',
    ]);
  });

  it('totals open exposure without closed claims', async () => {
    const el = await render(() => of(claims));

    expect(el.textContent).toContain('$6,000');
  });

  it('shows an empty state for a status with no claims', async () => {
    const el = await render(() => of(claims), 'Subrogation');

    expect(rows(el)).toHaveLength(0);
    expect(el.textContent).toContain('No claims with this status');
  });

  it('shows an error with a retry when the API fails', async () => {
    const el = await render(() => throwError(() => new Error('boom')));

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('Could not load claims');
  });
});
