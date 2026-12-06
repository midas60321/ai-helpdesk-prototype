import { createFeature, createReducer, on } from '@ngrx/store';
import { Ticket, TicketPriority } from '../models/ticket.model';
import * as TicketsActions from './tickets.actions';

export interface TicketsState {
  tickets: Ticket[];
  search: string;
  priority: TicketPriority | 'ALL';
  pageIndex: number;
  error: string | null;
}

const initialState: TicketsState = { tickets: [], search: '', priority: 'ALL', pageIndex: 0, error: null };

export const ticketsFeature = createFeature({
  name: 'tickets',
  reducer: createReducer(
    initialState,
    on(TicketsActions.setSearch, (state: TicketsState, { search }: { search: string }): TicketsState => ({ ...state, search, pageIndex: 0 })),
    on(TicketsActions.setPriority, (state: TicketsState, { priority }: { priority: TicketPriority | 'ALL' }): TicketsState => ({ ...state, priority, pageIndex: 0 })),
    on(TicketsActions.setPage, (state: TicketsState, { pageIndex }: { pageIndex: number }): TicketsState => ({ ...state, pageIndex })),
    on(TicketsActions.addTicket, (state: TicketsState, { ticket }: { ticket: Ticket }): TicketsState => ({ ...state, tickets: [ticket, ...state.tickets], pageIndex: 0 })),
    on(TicketsActions.loadTicketsSuccess, (state: TicketsState, { tickets }: { tickets: Ticket[] }): TicketsState => ({ ...state, tickets, error: null })),
    on(TicketsActions.loadTicketsFailure, (state: TicketsState, { message }: { message: string }): TicketsState => ({ ...state, error: message })),
    on(TicketsActions.submitTicketSuccess, (state: TicketsState, { ticket }: { ticket: Ticket }): TicketsState => ({ ...state, tickets: [ticket, ...state.tickets.filter((current: Ticket): boolean => current.id !== ticket.id)], pageIndex: 0 })),
  ),
});
