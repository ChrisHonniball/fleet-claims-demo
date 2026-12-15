import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'claims' },
  {
    path: 'claims',
    title: 'Claims dashboard | Fleet Claims',
    loadComponent: () => import('./claims/page').then((m) => m.ClaimsDashboard),
  },
  {
    // Must stay above ':id' so "new" is not treated as a claim id.
    path: 'claims/new',
    title: 'Report an accident | Fleet Claims',
    loadComponent: () => import('./claims/new/page').then((m) => m.AccidentIntake),
  },
  {
    path: 'claims/:id',
    title: 'Claim detail | Fleet Claims',
    loadComponent: () => import('./claims/[id]/page').then((m) => m.ClaimDetail),
  },
  {
    path: '**',
    title: 'Not found | Fleet Claims',
    loadComponent: () => import('./not-found').then((m) => m.NotFound),
  },
];
