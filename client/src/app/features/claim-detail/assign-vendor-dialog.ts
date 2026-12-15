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
  template: `
    <dialog
      #dialog
      class="m-auto w-full max-w-xl rounded-lg p-0 shadow-xl"
      aria-labelledby="assign-title"
      (cancel)="$event.preventDefault(); cancelled.emit()"
      (click)="onBackdropClick($event)"
    >
      <form
        method="dialog"
        class="flex max-h-[85vh] flex-col"
        (submit)="$event.preventDefault(); confirm()"
      >
        <div class="border-b border-slate-200 px-6 py-4">
          <h2 id="assign-title" class="text-lg font-semibold text-slate-900">
            Assign repair vendor
          </h2>
          <p class="mt-1 text-sm text-slate-600">
            Claim {{ claimNumber() }}. Choosing a vendor moves the claim from Reported to Assigned.
          </p>
        </div>

        <fieldset class="overflow-y-auto px-6 py-4">
          <legend class="sr-only">Repair vendors</legend>
          <ul class="flex flex-col gap-2">
            @for (vendor of vendors(); track vendor.id) {
              <li>
                <label
                  class="flex cursor-pointer items-start gap-3 rounded border border-slate-200 p-3 hover:bg-slate-50 has-[:checked]:border-blue-600 has-[:checked]:bg-blue-50"
                >
                  <input
                    type="radio"
                    name="vendor"
                    class="mt-1"
                    [value]="vendor.id"
                    [checked]="selectedId() === vendor.id"
                    (change)="selectedId.set(vendor.id)"
                  />
                  <span>
                    <span class="block font-medium text-slate-900">{{ vendor.name }}</span>
                    <span class="block text-sm text-slate-600">
                      {{ vendor.city }}. {{ vendor.specialty }}. {{ vendor.phone }}
                    </span>
                  </span>
                </label>
              </li>
            }
          </ul>
        </fieldset>

        @if (error()) {
          <p role="alert" class="mx-6 mb-2 rounded bg-red-50 px-3 py-2 text-sm text-red-800">
            {{ error() }}
          </p>
        }

        <div class="flex justify-end gap-3 border-t border-slate-200 bg-slate-50 px-6 py-4">
          <button
            type="button"
            class="rounded px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-200"
            (click)="cancelled.emit()"
          >
            Cancel
          </button>
          <button
            type="submit"
            class="rounded bg-blue-700 px-4 py-2 text-sm font-medium text-white hover:bg-blue-800 disabled:cursor-not-allowed disabled:opacity-50"
            [disabled]="selectedId() === null || busy()"
          >
            {{ busy() ? 'Assigning...' : 'Confirm assignment' }}
          </button>
        </div>
      </form>
    </dialog>
  `,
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
