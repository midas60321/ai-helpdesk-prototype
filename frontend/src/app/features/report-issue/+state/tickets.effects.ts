import { inject, Injectable } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, exhaustMap, map, of, switchMap } from 'rxjs';
import { tap } from 'rxjs';
import { MatSnackBar } from '@angular/material/snack-bar';
import { HttpErrorResponse, HttpResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { TicketsApiService } from '../services/tickets-api.service';
import { ApiHealth, Ticket, TicketDetail, TicketPage } from '../models/ticket.model';
import * as TicketActions from './tickets.actions';

@Injectable()
export class TicketsEffects {
  private readonly actions: Actions = inject(Actions);
  private readonly api: TicketsApiService = inject(TicketsApiService);
  private readonly snackBar: MatSnackBar = inject(MatSnackBar);
  private readonly router: Router = inject(Router);

  readonly load = createEffect(() => this.actions.pipe(
    ofType(TicketActions.loadTickets),
    switchMap(() => this.api.list().pipe(
      map((page: TicketPage) => TicketActions.loadTicketsSuccess({ tickets: page.items })),
      catchError(() => of(TicketActions.loadTicketsFailure({ message: 'A hibajegyek betöltése nem sikerült.' }))),
    )),
  ));

  readonly loadHealth = createEffect(() => this.actions.pipe(
    ofType(TicketActions.loadHealth),
    switchMap(() => this.api.health().pipe(
      map((health: ApiHealth) => TicketActions.loadHealthSuccess({ health })),
      catchError(() => of(TicketActions.loadHealthFailure())),
    )),
  ));

  readonly loadDetail = createEffect(() => this.actions.pipe(
    ofType(TicketActions.loadTicketDetail),
    switchMap(({ id }) => this.api.detail(id).pipe(
      map((ticket: TicketDetail) => TicketActions.loadTicketDetailSuccess({ ticket })),
      catchError(() => of(TicketActions.loadTicketDetailFailure({ message: 'A hibajegy részletei nem tölthetők be.' }))),
    )),
  ));

  readonly submit = createEffect(() => this.actions.pipe(
    ofType(TicketActions.submitTicket),
    exhaustMap(({ request }) => this.api.create(request).pipe(
      map((response: HttpResponse<Ticket>) => {
        if (!response.body) throw new Error('Empty ticket response');
        return TicketActions.submitTicketSuccess({ ticket: response.body, duplicate: response.status === 200 });
      }),
      catchError((error: unknown) => {
        const message: string = error instanceof HttpErrorResponse && error.status === 400
          ? 'A szerver elutasította a bejelentést. Ellenőrizd a kötelező mezőket és az e-mail-címet.'
          : 'A beküldés nem sikerült, vagy nem érkezett válasz. Ellenőrizd a listát, mielőtt újra próbálod.';
        return of(TicketActions.submitTicketFailure({ message }));
      }),
    )),
  ));

  readonly notifications = createEffect(() => this.actions.pipe(
    ofType(TicketActions.submitTicketSuccess, TicketActions.submitTicketFailure),
    tap((action) => {
      const message: string = action.type === TicketActions.submitTicketSuccess.type
        ? (action.duplicate ? 'Ez a bejelentés már létezik; új jegy nem készült.' : action.ticket.requiresHumanReview ? (['OpenRouter', 'Cloudflare'].includes(action.ticket.analysisProvider) ? 'AI-értékelés elkészült, jóváhagyásra vár.' : 'Helyi értékelés készült, jóváhagyásra vár.') : 'A hibajegy létrejött.')
        : 'A beküldés nem sikerült.';
      this.snackBar.open(message, 'Bezárás', { duration: 6000 });
    }),
  ), { dispatch: false });

  readonly close = createEffect(() => this.actions.pipe(
    ofType(TicketActions.closeTicket),
    exhaustMap(({ id }) => this.api.close(id).pipe(
      map((ticket: TicketDetail) => TicketActions.closeTicketSuccess({ ticket })),
      catchError(() => of(TicketActions.ticketMutationFailure({ message: 'A hibajegy lezárása nem sikerült.' }))),
    )),
  ));

  readonly approve = createEffect(() => this.actions.pipe(
    ofType(TicketActions.approveTicket),
    exhaustMap(({ id }) => this.api.approve(id).pipe(
      map((ticket: TicketDetail) => TicketActions.reviewTicketSuccess({ ticket })),
      catchError(() => of(TicketActions.ticketMutationFailure({ message: 'A hibajegy jóváhagyása vagy külső létrehozása nem sikerült.' }))),
    )),
  ));

  readonly reject = createEffect(() => this.actions.pipe(
    ofType(TicketActions.rejectTicket),
    exhaustMap(({ id }) => this.api.reject(id).pipe(
      map((ticket: TicketDetail) => TicketActions.reviewTicketSuccess({ ticket })),
      catchError(() => of(TicketActions.ticketMutationFailure({ message: 'A hibajegy elutasítása nem sikerült.' }))),
    )),
  ));

  readonly delete = createEffect(() => this.actions.pipe(
    ofType(TicketActions.deleteTicket),
    exhaustMap(({ id }) => this.api.delete(id).pipe(
      map(() => TicketActions.deleteTicketSuccess({ id })),
      catchError(() => of(TicketActions.ticketMutationFailure({ message: 'A hibajegy törlése nem sikerült.' }))),
    )),
  ));

  readonly mutationNotifications = createEffect(() => this.actions.pipe(
    ofType(TicketActions.closeTicketSuccess, TicketActions.deleteTicketSuccess, TicketActions.ticketMutationFailure),
    tap((action) => {
      const message: string = action.type === TicketActions.closeTicketSuccess.type ? 'A hibajegy lezárva.'
        : action.type === TicketActions.deleteTicketSuccess.type ? 'A hibajegy törölve.' : action.message;
      this.snackBar.open(message, 'Bezárás', { duration: 5000 });
      if (action.type === TicketActions.deleteTicketSuccess.type) void this.router.navigateByUrl('/');
    }),
  ), { dispatch: false });
}
