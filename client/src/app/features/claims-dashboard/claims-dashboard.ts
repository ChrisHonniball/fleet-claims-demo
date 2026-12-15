import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ClaimsApi } from '../../core/claims-api';
import { CLAIM_STATUSES, ClaimStatus, STATUS_LABELS } from '../../core/models';
import { STATUS_STYLES, StatusBadge } from '../../shared/status-badge';

@Component({
  selector: 'app-claims-dashboard',
  imports: [RouterLink, StatusBadge, CurrencyPipe, DatePipe],
  templateUrl: './claims-dashboard.html',
})
export class ClaimsDashboard {
  private readonly api = inject(ClaimsApi);

  /** Bound from the `?status=` query string (withComponentInputBinding), so filters are linkable. */
  readonly status = input<string>();

  protected readonly statuses = CLAIM_STATUSES;
  protected readonly labels = STATUS_LABELS;
  protected readonly styles = STATUS_STYLES;

  protected readonly claims = rxResource({ stream: () => this.api.list() });

  /** `value()` throws while a resource is in the error state, so read it through here. */
  protected readonly all = computed(() => (this.claims.hasValue() ? this.claims.value() : []));

  protected readonly selected = computed<ClaimStatus | null>(
    () => CLAIM_STATUSES.find((s) => s === this.status()) ?? null,
  );

  protected readonly counts = computed(() => {
    const counts = Object.fromEntries(CLAIM_STATUSES.map((s) => [s, 0])) as Record<
      ClaimStatus,
      number
    >;
    for (const claim of this.all()) {
      counts[claim.status]++;
    }
    return counts;
  });

  protected readonly visible = computed(() => {
    const selected = this.selected();
    const all = this.all();
    return selected ? all.filter((c) => c.status === selected) : all;
  });

  protected readonly openExposure = computed(() =>
    this.all()
      .filter((c) => c.status !== 'Closed')
      .reduce((sum, c) => sum + c.estimatedCost, 0),
  );
}
