import { inject, Injectable } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, map, of, switchMap } from 'rxjs';
import { tap } from 'rxjs';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TicketsApiService } from '../services/tickets-api.service';
import { Ticket, TicketPage } from '../models/ticket.model';
import * as TicketActions from './tickets.actions';

@Injectable()
export class TicketsEffects {
  private readonly actions: Actions = inject(Actions);
  private readonly api: TicketsApiService = inject(TicketsApiService);
  private readonly snackBar: MatSnackBar = inject(MatSnackBar);

  readonly load = createEffect(() => this.actions.pipe(
    ofType(TicketActions.loadTickets),
    switchMap(() => this.api.list().pipe(
      map((page: TicketPage) => TicketActions.loadTicketsSuccess({ tickets: page.items })),
      catchError(() => of(TicketActions.loadTicketsFailure({ message: 'A hibajegyek betöltése nem sikerült.' }))),
    )),
  ));

  readonly submit = createEffect(() => this.actions.pipe(
    ofType(TicketActions.submitTicket),
    switchMap(({ request }) => this.api.create(request).pipe(
      map((ticket: Ticket) => TicketActions.submitTicketSuccess({ ticket })),
      catchError(() => of(TicketActions.submitTicketFailure({ message: 'A beküldés nem sikerült. Próbáld újra.' }))),
    )),
  ));

  readonly notifications = createEffect(() => this.actions.pipe(
    ofType(TicketActions.submitTicketSuccess, TicketActions.submitTicketFailure),
    tap((action) => {
      const message: string = action.type === TicketActions.submitTicketSuccess.type
        ? 'A hibajegy rögzítve. Az értékelés megjelent a listában.' : 'A beküldés nem sikerült.';
      this.snackBar.open(message, 'Bezárás', { duration: 6000 });
    }),
  ), { dispatch: false });
}
