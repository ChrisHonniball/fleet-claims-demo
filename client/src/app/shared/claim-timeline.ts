import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { STATUS_LABELS, TimelineEntry } from '../core/models';
import { STATUS_STYLES } from './status-badge';

@Component({
  selector: 'app-claim-timeline',
  imports: [DatePipe],
  templateUrl: './claim-timeline.html',
})
export class ClaimTimeline {
  readonly entries = input.required<TimelineEntry[]>();

  protected readonly labels = STATUS_LABELS;
  protected readonly styles = STATUS_STYLES;
}
