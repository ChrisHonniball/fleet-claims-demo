import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { makeDetail, vendors } from '../../../testing/fixtures';
import { ClaimsApi, LookupsApi } from '../../core/claims-api';
import { ClaimDetail as ClaimDetailModel } from '../../core/models';
import { ClaimDetail } from './claim-detail';

// jsdom has no <dialog> modal support, so give it the minimum the component calls.
beforeAll(() => {
  HTMLDialogElement.prototype.showModal ??= function (this: HTMLDialogElement) {
    this.setAttribute('open', '');
  };
});

const assigned = makeDetail({
  status: 'Assigned',
  vendor: vendors[0],
  nextStatuses: ['InRepair'],
  timeline: [
    {
      status: 'Reported',
      occurredAt: '2026-12-10T17:00:00Z',
      note: 'Accident reported by driver.',
    },
    {
      status: 'Assigned',
      occurredAt: '2026-12-11T09:00:00Z',
      note: 'Assigned to Lakeshore Collision & Frame.',
    },
  ],
});

async function render(api: Partial<Record<keyof ClaimsApi, unknown>>, detail = makeDetail()) {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: ClaimsApi, useValue: { get: () => of(detail), ...api } },
      { provide: LookupsApi, useValue: { vendors$: of(vendors) } },
    ],
  });
  const fixture = TestBed.createComponent(ClaimDetail);
  fixture.componentRef.setInput('id', '1');
  await fixture.whenStable();
  const el = fixture.nativeElement as HTMLElement;
  const button = (text: string) =>
    Array.from(el.querySelectorAll('button')).find((b) => b.textContent?.includes(text));
  return { fixture, el, button };
}

describe('ClaimDetail', () => {
  it('shows the claim, its status and the timeline', async () => {
    const { el } = await render({});

    expect(el.querySelector('h1')?.textContent).toContain('CLM-2026-00001');
    expect(el.textContent).toContain('Rear-ended while stopped in traffic.');
    expect(el.textContent).toContain('Accident reported by driver.');
    expect(el.textContent).toContain('Not assigned yet.');
  });

  it('only offers vendor assignment while the claim is Reported', async () => {
    const reported = await render({});
    expect(reported.button('Assign repair vendor')).toBeDefined();
    TestBed.resetTestingModule();

    const later = await render({}, assigned);
    expect(later.button('Assign repair vendor')).toBeUndefined();
    expect(later.button('Move to In Repair')).toBeDefined();
  });

  it('assigns a vendor through the confirmation dialog', async () => {
    const assignVendor = vi.fn(() => of(assigned));
    const { el, button, fixture } = await render({ assignVendor });

    button('Assign repair vendor')!.click();
    await fixture.whenStable();
    const dialog = el.querySelector('dialog')!;
    expect(dialog.textContent).toContain('Parma Fleet Body Works');

    const confirm = button('Confirm assignment') as HTMLButtonElement;
    expect(confirm.disabled).toBe(true);

    const radio = dialog.querySelectorAll<HTMLInputElement>('input[type="radio"]')[0];
    radio.dispatchEvent(new Event('change', { bubbles: true }));
    await fixture.whenStable();
    expect(confirm.disabled).toBe(false);

    dialog.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();

    expect(assignVendor).toHaveBeenCalledWith(1, 1);
    expect(el.querySelector('dialog')).toBeNull();
    expect(el.textContent).toContain('Lakeshore Collision & Frame');
    expect(el.textContent).toContain('Assigned to Lakeshore Collision & Frame.');
  });

  it('closes the dialog without changing anything on cancel', async () => {
    const assignVendor = vi.fn();
    const { el, button, fixture } = await render({ assignVendor });

    button('Assign repair vendor')!.click();
    await fixture.whenStable();
    button('Cancel')!.click();
    await fixture.whenStable();

    expect(el.querySelector('dialog')).toBeNull();
    expect(assignVendor).not.toHaveBeenCalled();
  });

  it('keeps the dialog open and shows the API error when assignment fails', async () => {
    const assignVendor = vi.fn(() =>
      throwError(() => new Error('nope')),
    ) as unknown as () => ReturnType<ClaimsApi['assignVendor']>;
    const { el, button, fixture } = await render({ assignVendor });

    button('Assign repair vendor')!.click();
    await fixture.whenStable();
    const dialog = el.querySelector('dialog')!;
    dialog
      .querySelectorAll<HTMLInputElement>('input[type="radio"]')[1]
      .dispatchEvent(new Event('change', { bubbles: true }));
    await fixture.whenStable();
    dialog.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();

    expect(el.querySelector('dialog')).not.toBeNull();
    expect(dialog.querySelector('[role="alert"]')?.textContent).toContain('Something went wrong');
  });

  it('advances the status from the action buttons', async () => {
    const inRepair: ClaimDetailModel = makeDetail({ status: 'InRepair', nextStatuses: ['Closed'] });
    const changeStatus = vi.fn(() => of(inRepair));
    const { el, button, fixture } = await render({ changeStatus }, assigned);

    button('Move to In Repair')!.click();
    await fixture.whenStable();

    expect(changeStatus).toHaveBeenCalledWith(1, 'InRepair');
    expect(button('Move to Closed')).toBeDefined();
    expect(el.querySelector('app-status-badge')?.textContent).toContain('In Repair');
  });

  it('shows an error when the claim cannot be loaded', async () => {
    const { el } = await render({ get: () => throwError(() => new Error('404')) });

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('Could not load this claim');
  });
});
