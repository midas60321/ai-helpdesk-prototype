import type { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: 'priority-matrix',
    loadComponent: () => import('./features/report-issue/components/priority-matrix/priority-matrix.component')
      .then(module => module.PriorityMatrixComponent),
  },
  {
    path: '',
    loadChildren: () => import('./features/report-issue/report-issue.routes').then(module => module.REPORT_ISSUE_ROUTES),
  },
];
