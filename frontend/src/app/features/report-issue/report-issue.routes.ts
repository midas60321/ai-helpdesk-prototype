import { importProvidersFrom } from '@angular/core';
import type { Routes } from '@angular/router';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { provideState } from '@ngrx/store';
import { provideEffects } from '@ngrx/effects';
import { ticketsFeature } from './+state/tickets.reducer';
import { TicketsEffects } from './+state/tickets.effects';

export const REPORT_ISSUE_ROUTES: Routes = [{
  path: '',
  providers: [provideState(ticketsFeature), provideEffects(TicketsEffects), importProvidersFrom(MatSnackBarModule)],
  children: [
    { path: '', pathMatch: 'full', loadComponent: () => import('./components/landing/landing.component').then((component) => component.LandingComponent) },
    { path: 'tickets/:id', loadComponent: () => import('./components/ticket-details/ticket-details.component').then((component) => component.TicketDetailsComponent) },
  ],
}];
