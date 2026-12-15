import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { driver, makeDetail, vehicle } from '../../../testing/fixtures';
import { ClaimsApi, LookupsApi } from '../../core/claims-api';
import { AccidentIntake } from './accident-intake';

function setup() {
  const create = vi.fn(() => of(makeDetail({ id: 42 })));
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: ClaimsApi, useValue: { create } },
      {
        provide: LookupsApi,
        useValue: { vehicles$: of([vehicle]), drivers$: of([driver]), vendors$: of([]) },
      },
    ],
  });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  const fixture = TestBed.createComponent(AccidentIntake);
  const el = fixture.nativeElement as HTMLElement;

  /** Browsers fire `input` for text fields and selects alike, which is what signal forms listens to. */
  const set = async (selector: string, value: string) => {
    const control = el.querySelector<HTMLInputElement>(selector)!;
    control.value = value;
    control.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();
  };
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };

  return { fixture, el, create, navigate, set, submit };
}

describe('AccidentIntake', () => {
  it('blocks submission and shows a message for each missing required field', async () => {
    const { el, create, submit, fixture } = setup();
    await fixture.whenStable();

    await submit();

    const messages = Array.from(el.querySelectorAll('[role="alert"] li')).map(
      (li) => li.textContent,
    );
    expect(messages).toContain('Select the vehicle that was involved.');
    expect(messages).toContain('Select the driver.');
    expect(messages).toContain('Enter where the accident happened.');
    expect(messages).toContain('Describe what happened.');
    expect(messages).toContain('Enter an estimate. Use 0 if unknown.');
    expect(create).not.toHaveBeenCalled();
  });

  it('asks for more detail when the description is too short', async () => {
    const { el, set, fixture } = setup();
    await fixture.whenStable();

    await set('#description', 'Dented');
    el.querySelector<HTMLTextAreaElement>('#description')!.dispatchEvent(new Event('blur'));
    await fixture.whenStable();

    expect(el.textContent).toContain('Add a little more detail');
  });

  it('rejects an accident date in the future', async () => {
    const { el, set, fixture } = setup();
    await fixture.whenStable();

    await set('#incident-date', '2999-01-01T10:00');
    el.querySelector<HTMLInputElement>('#incident-date')!.dispatchEvent(new Event('blur'));
    await fixture.whenStable();

    expect(el.textContent).toContain('The accident cannot be in the future.');
  });

  it('submits a valid claim and opens it', async () => {
    const { set, submit, create, navigate, fixture } = setup();
    await fixture.whenStable();

    await set('#vehicle', '1');
    await set('#driver', '1');
    await set('#incident-date', '2026-12-10T14:30');
    await set('#location', '  I-90 EB at E 55th St  ');
    await set('#description', 'Rear-ended while stopped in traffic.');
    await set('#cost', '2400');
    await submit();

    expect(create).toHaveBeenCalledTimes(1);
    const [payload] = create.mock.calls[0] as unknown as [Record<string, unknown>];
    expect(payload).toMatchObject({
      vehicleId: 1,
      driverId: 1,
      location: 'I-90 EB at E 55th St',
      description: 'Rear-ended while stopped in traffic.',
      estimatedCost: 2400,
      atFault: false,
      policeReportNumber: null,
    });
    expect(navigate).toHaveBeenCalledWith(['/claims', 42]);
  });
});
