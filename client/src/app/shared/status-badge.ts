import { Component, computed, input } from '@angular/core';
import { ClaimStatus, STATUS_LABELS } from '../core/models';

/** Tailwind classes per status. Full class names so the Tailwind scanner can see them. */
export const STATUS_STYLES: Record<ClaimStatus, { badge: string; accent: string }> = {
  Reported: { badge: 'bg-amber-100 text-amber-900 ring-amber-300', accent: 'bg-amber-400' },
  Assigned: { badge: 'bg-sky-100 text-sky-900 ring-sky-300', accent: 'bg-sky-500' },
  InRepair: { badge: 'bg-violet-100 text-violet-900 ring-violet-300', accent: 'bg-violet-500' },
  Subrogation: { badge: 'bg-teal-100 text-teal-900 ring-teal-300', accent: 'bg-teal-500' },
  Closed: { badge: 'bg-slate-200 text-slate-800 ring-slate-300', accent: 'bg-slate-400' },
};

@Component({
  selector: 'app-status-badge',
  template: `<span
    class="inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ring-inset"
    [class]="styles()"
    >{{ label() }}</span
  >`,
})
export class StatusBadge {
  readonly status = input.required<ClaimStatus>();

  protected readonly label = computed(() => STATUS_LABELS[this.status()]);
  protected readonly styles = computed(() => STATUS_STYLES[this.status()].badge);
}
