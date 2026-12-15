import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found',
  imports: [RouterLink],
  template: `
    <section class="mx-auto max-w-xl py-16 text-center">
      <h1 class="text-2xl font-semibold text-slate-900">Page not found</h1>
      <p class="mt-2 text-slate-600">That page does not exist.</p>
      <a routerLink="/claims" class="mt-6 inline-block font-medium text-blue-700 hover:underline">
        Back to the claims dashboard
      </a>
    </section>
  `,
})
export class NotFound {}
