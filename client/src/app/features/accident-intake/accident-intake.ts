import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  FormField,
  FormRoot,
  form,
  maxLength,
  min,
  minLength,
  required,
  validate,
} from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { apiErrorMessage } from '../../core/api-error';
import { ClaimsApi, LookupsApi } from '../../core/claims-api';
import { FieldErrors } from '../../shared/field-errors';

interface IntakeModel {
  vehicleId: string;
  driverId: string;
  incidentDate: string;
  location: string;
  description: string;
  estimatedCost: number | null;
  atFault: boolean;
  policeReportNumber: string;
}

/** `yyyy-MM-ddTHH:mm` in local time, the format <input type="datetime-local"> expects. */
export function toLocalInputValue(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

@Component({
  selector: 'app-accident-intake',
  imports: [FormField, FormRoot, FieldErrors, RouterLink],
  templateUrl: './accident-intake.html',
})
export class AccidentIntake {
  private readonly api = inject(ClaimsApi);
  private readonly router = inject(Router);
  private readonly lookups = inject(LookupsApi);

  protected readonly vehicles = toSignal(this.lookups.vehicles$, { initialValue: [] });
  protected readonly drivers = toSignal(this.lookups.drivers$, { initialValue: [] });
  protected readonly submitError = signal<string | null>(null);

  protected readonly model = signal<IntakeModel>({
    vehicleId: '',
    driverId: '',
    incidentDate: toLocalInputValue(new Date()),
    location: '',
    description: '',
    estimatedCost: null,
    atFault: false,
    policeReportNumber: '',
  });

  protected readonly claimForm = form(
    this.model,
    (path) => {
      required(path.vehicleId, { message: 'Select the vehicle that was involved.' });
      required(path.driverId, { message: 'Select the driver.' });

      required(path.incidentDate, { message: 'Enter when the accident happened.' });
      validate(path.incidentDate, ({ value }) =>
        value() && new Date(value()).getTime() > Date.now()
          ? { kind: 'future', message: 'The accident cannot be in the future.' }
          : undefined,
      );

      required(path.location, { message: 'Enter where the accident happened.' });
      maxLength(path.location, 200, { message: 'Keep the location under 200 characters.' });

      required(path.description, { message: 'Describe what happened.' });
      minLength(path.description, 10, {
        message: 'Add a little more detail (at least 10 characters).',
      });
      maxLength(path.description, 2000, {
        message: 'Keep the description under 2,000 characters.',
      });

      required(path.estimatedCost, { message: 'Enter an estimate. Use 0 if unknown.' });
      min(path.estimatedCost, 0, { message: 'The estimate cannot be negative.' });

      maxLength(path.policeReportNumber, 40, {
        message: 'Keep the report number under 40 characters.',
      });
    },
    {
      submission: {
        action: async () => {
          this.submitError.set(null);
          const value = this.model();
          try {
            const claim = await firstValueFrom(
              this.api.create({
                vehicleId: Number(value.vehicleId),
                driverId: Number(value.driverId),
                incidentDate: new Date(value.incidentDate).toISOString(),
                location: value.location.trim(),
                description: value.description.trim(),
                estimatedCost: value.estimatedCost ?? 0,
                atFault: value.atFault,
                policeReportNumber: value.policeReportNumber.trim() || null,
              }),
            );
            await this.router.navigate(['/claims', claim.id]);
          } catch (error) {
            this.submitError.set(apiErrorMessage(error));
          }
          return undefined;
        },
      },
    },
  );
}
