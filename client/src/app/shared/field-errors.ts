import { Component, input } from '@angular/core';

/** The slice of a signal-forms field this component reads. Any `FieldTree` satisfies it. */
export type ErrorSource = () => {
  touched(): boolean;
  invalid(): boolean;
  errors(): readonly { kind: string; message?: string }[];
};

/** Shows a field's validation messages once the user has touched it (or tried to submit). */
@Component({
  selector: 'app-field-errors',
  template: `
    @let state = field()();
    @if (state.touched() && state.invalid()) {
      <ul class="mt-1 text-sm text-red-700" role="alert">
        @for (error of state.errors(); track error.kind) {
          <li>{{ error.message }}</li>
        }
      </ul>
    }
  `,
})
export class FieldErrors {
  readonly field = input.required<ErrorSource>();
}
