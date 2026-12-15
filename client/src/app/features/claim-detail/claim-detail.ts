import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { ClaimsApi, LookupsApi } from '../../core/claims-api';
import { apiErrorMessage } from '../../core/api-error';
import { ClaimDetail as ClaimDetailModel, ClaimStatus, STATUS_LABELS } from '../../core/models';
import { ClaimTimeline } from '../../shared/claim-timeline';
import { StatusBadge } from '../../shared/status-badge';
import { AssignVendorDialog } from './assign-vendor-dialog';

@Component({
  selector: 'app-claim-detail',
  imports: [RouterLink, StatusBadge, ClaimTimeline, AssignVendorDialog, CurrencyPipe, DatePipe],
  templateUrl: './claim-detail.html',
})
export class ClaimDetail {
  private readonly api = inject(ClaimsApi);

  /** Route parameter, bound by withComponentInputBinding(). */
  readonly id = input.required<string>();

  protected readonly labels = STATUS_LABELS;
  protected readonly vendors = toSignal(inject(LookupsApi).vendors$, { initialValue: [] });

  protected readonly claim = rxResource({
    params: () => Number(this.id()),
    stream: ({ params }) => this.api.get(params),
  });

  protected readonly assigning = signal(false);
  protected readonly busy = signal(false);
  protected readonly actionError = signal<string | null>(null);

  /** Moves other than "Assigned", which has its own dialog. */
  protected readonly advanceOptions = computed<ClaimStatus[]>(() =>
    this.claim.hasValue() ? this.claim.value().nextStatuses.filter((s) => s !== 'Assigned') : [],
  );

  protected readonly canAssign = computed(
    () => this.claim.hasValue() && this.claim.value().nextStatuses.includes('Assigned'),
  );

  protected openAssign(): void {
    this.actionError.set(null);
    this.assigning.set(true);
  }

  protected closeAssign(): void {
    this.assigning.set(false);
    this.actionError.set(null);
  }

  protected assignVendor(vendorId: number): void {
    this.run(this.api.assignVendor(Number(this.id()), vendorId), () => this.assigning.set(false));
  }

  protected advance(status: ClaimStatus): void {
    this.run(this.api.changeStatus(Number(this.id()), status));
  }

  private run(request: Observable<ClaimDetailModel>, onSuccess?: () => void): void {
    this.busy.set(true);
    this.actionError.set(null);
    request.subscribe({
      next: (updated: ClaimDetailModel) => {
        this.claim.set(updated);
        this.busy.set(false);
        onSuccess?.();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.actionError.set(apiErrorMessage(error));
      },
    });
  }
}
