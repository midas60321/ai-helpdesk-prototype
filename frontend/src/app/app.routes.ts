import { Routes } from '@angular/router';
export const routes: Routes = [{
  path: '',
  loadChildren: () => import('./features/report-issue/report-issue.routes').then((routes) => routes.REPORT_ISSUE_ROUTES),
}];
