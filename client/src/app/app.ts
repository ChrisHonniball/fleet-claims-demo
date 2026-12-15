import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <header class="bg-slate-900 text-white">
      <div class="mx-auto flex max-w-screen-2xl items-center justify-between px-4 py-3 sm:px-6">
        <a
          routerLink="/claims"
          class="flex items-center gap-2 text-lg font-semibold tracking-tight"
        >
          <span class="inline-block h-6 w-6 rounded bg-amber-400" aria-hidden="true"></span>
          Fleet Claims
        </a>
        <nav class="flex items-center gap-1 text-sm font-medium" aria-label="Main">
          <a
            routerLink="/claims"
            routerLinkActive="bg-slate-700"
            [routerLinkActiveOptions]="{ exact: true }"
            class="rounded px-3 py-2 hover:bg-slate-800"
            >Dashboard</a
          >
          <a
            routerLink="/claims/new"
            routerLinkActive="bg-amber-300"
            class="rounded bg-amber-400 px-3 py-2 text-slate-900 hover:bg-amber-300"
            >Report an accident</a
          >
        </nav>
      </div>
    </header>
    <main class="mx-auto max-w-screen-2xl px-4 py-6 sm:px-6">
      <router-outlet />
    </main>
    <footer class="mx-auto max-w-screen-2xl px-4 pb-8 text-xs text-slate-500 sm:px-6">
      Portfolio demo. All vehicles, drivers, vendors and claims are fictional.
    </footer>
  `,
})
export class App {}
