import { Routes } from '@angular/router';
import { provideState } from '@ngrx/store';
import { provideEffects } from '@ngrx/effects';
import { ticketsFeature } from './+state/tickets.reducer';
import { TicketsEffects } from './+state/tickets.effects';

export const REPORT_ISSUE_ROUTES: Routes = [{
  path: '',
  providers: [provideState(ticketsFeature), provideEffects(TicketsEffects)],
  children: [
    { path: '', pathMatch: 'full', loadComponent: () => import('./components/landing/landing.component').then((component) => component.LandingComponent) },
    { path: 'tickets/:id', loadComponent: () => import('./components/ticket-details/ticket-details.component').then((component) => component.TicketDetailsComponent) },
    { path: 'priority-matrix', loadComponent: () => import('./components/priority-matrix/priority-matrix.component').then((component) => component.PriorityMatrixComponent) },
  ],
}];
