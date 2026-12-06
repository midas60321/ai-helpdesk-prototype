import { createAction, props } from '@ngrx/store';
import { Ticket, TicketPriority } from '../models/ticket.model';

export const setSearch = createAction('[Tickets] Set search', props<{ search: string }>());
export const setPriority = createAction('[Tickets] Set priority', props<{ priority: TicketPriority | 'ALL' }>());
export const setPage = createAction('[Tickets] Set page', props<{ pageIndex: number }>());
export const addTicket = createAction('[Tickets] Add ticket', props<{ ticket: Ticket }>());
export const loadTickets = createAction('[Tickets] Load');
export const loadTicketsSuccess = createAction('[Tickets] Load success', props<{ tickets: Ticket[] }>());
export const loadTicketsFailure = createAction('[Tickets] Load failure', props<{ message: string }>());
export const submitTicket = createAction('[Tickets] Submit', props<{ request: import('../models/ticket.model').CreateTicketRequest }>());
export const submitTicketSuccess = createAction('[Tickets] Submit success', props<{ ticket: Ticket }>());
export const submitTicketFailure = createAction('[Tickets] Submit failure', props<{ message: string }>());
