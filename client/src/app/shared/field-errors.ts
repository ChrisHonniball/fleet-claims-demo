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
  templateUrl: './field-errors.html',
})
export class FieldErrors {
  readonly field = input.required<ErrorSource>();
}
