import {
  Component,
  ElementRef,
  afterNextRender,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Vendor } from '../../core/models';

/**
 * Confirmation modal for assigning a repair vendor. Uses the native <dialog> element, so the
 * browser provides the focus trap, the backdrop and Esc-to-close.
 */
@Component({
  selector: 'app-assign-vendor-dialog',
  templateUrl: './assign-vendor-dialog.html',
})
export class AssignVendorDialog {
  readonly claimNumber = input.required<string>();
  readonly vendors = input.required<Vendor[]>();
  readonly busy = input(false);
  readonly error = input<string | null>(null);

  readonly confirmed = output<number>();
  readonly cancelled = output<void>();

  protected readonly selectedId = signal<number | null>(null);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    afterNextRender(() => this.dialog().nativeElement.showModal());
  }

  protected confirm(): void {
    const id = this.selectedId();
    if (id !== null && !this.busy()) {
      this.confirmed.emit(id);
    }
  }

  protected onBackdropClick(event: MouseEvent): void {
    // Clicks on the <dialog> element itself (not its children) land on the backdrop.
    if (event.target === this.dialog().nativeElement) {
      this.cancelled.emit();
    }
  }
}
