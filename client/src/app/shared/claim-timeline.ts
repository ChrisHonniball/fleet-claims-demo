import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { STATUS_LABELS, TimelineEntry } from '../core/models';
import { STATUS_STYLES } from './status-badge';

@Component({
  selector: 'app-claim-timeline',
  imports: [DatePipe],
  template: `
    <ol class="relative ml-3 border-l-2 border-slate-200">
      @for (entry of entries(); track $index; let last = $last) {
        <li class="relative pb-6 pl-6" [class.pb-0]="last">
          <span
            class="absolute -left-[9px] top-1 h-4 w-4 rounded-full ring-4 ring-white"
            [class]="styles[entry.status].accent"
            aria-hidden="true"
          ></span>
          <div class="flex flex-wrap items-baseline gap-x-3">
            <h3 class="font-semibold text-slate-900">{{ labels[entry.status] }}</h3>
            <time class="text-sm text-slate-500" [attr.datetime]="entry.occurredAt">
              {{ entry.occurredAt | date: 'MMM d, y, h:mm a' }}
            </time>
          </div>
          @if (entry.note) {
            <p class="mt-0.5 text-sm text-slate-600">{{ entry.note }}</p>
          }
        </li>
      }
    </ol>
  `,
})
export class ClaimTimeline {
  readonly entries = input.required<TimelineEntry[]>();

  protected readonly labels = STATUS_LABELS;
  protected readonly styles = STATUS_STYLES;
}
