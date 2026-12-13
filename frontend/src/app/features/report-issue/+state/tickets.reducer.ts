import { createFeature, createReducer, on } from '@ngrx/store';
import { ApiHealth, Ticket, TicketDetail, TicketPriority } from '../models/ticket.model';
import * as TicketsActions from './tickets.actions';

export interface TicketsState {
  tickets: Ticket[];
  search: string;
  priority: TicketPriority | 'ALL';
  pageIndex: number;
  error: string | null;
  health: ApiHealth | null;
  submitting: boolean;
  submitError: string | null;
  submitResult: Ticket | null;
  submitDuplicate: boolean;
  detail: TicketDetail | null;
  detailLoading: boolean;
  detailError: string | null;
  mutating: boolean;
  mutationError: string | null;
}

const initialState: TicketsState = { tickets: [], search: '', priority: 'ALL', pageIndex: 0, error: null, health: null, submitting: false, submitError: null, submitResult: null, submitDuplicate: false, detail: null, detailLoading: false, detailError: null, mutating: false, mutationError: null };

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
    on(TicketsActions.loadHealthSuccess, (state: TicketsState, { health }: { health: ApiHealth }): TicketsState => ({ ...state, health })),
    on(TicketsActions.loadHealthFailure, (state: TicketsState): TicketsState => ({ ...state, health: null })),
    on(TicketsActions.loadTicketDetail, (state: TicketsState): TicketsState => ({ ...state, detail: null, detailLoading: true, detailError: null })),
    on(TicketsActions.loadTicketDetailSuccess, (state: TicketsState, { ticket }: { ticket: TicketDetail }): TicketsState => ({ ...state, detail: ticket, detailLoading: false })),
    on(TicketsActions.loadTicketDetailFailure, (state: TicketsState, { message }: { message: string }): TicketsState => ({ ...state, detailLoading: false, detailError: message })),
    on(TicketsActions.resetSubmission, (state: TicketsState): TicketsState => ({ ...state, submitResult: null, submitDuplicate: false, submitError: null, mutationError: null })),
    on(TicketsActions.submitTicket, (state: TicketsState): TicketsState => ({ ...state, submitting: true, submitError: null, submitResult: null, submitDuplicate: false })),
    on(TicketsActions.submitTicketFailure, (state: TicketsState, { message }: { message: string }): TicketsState => ({ ...state, submitting: false, submitError: message })),
    on(TicketsActions.submitTicketSuccess, (state: TicketsState, { ticket, duplicate }: { ticket: Ticket; duplicate: boolean }): TicketsState => ({ ...state, submitting: false, submitError: null, submitResult: ticket, submitDuplicate: duplicate, tickets: duplicate ? state.tickets : [ticket, ...state.tickets.filter((current: Ticket): boolean => current.id !== ticket.id)], pageIndex: duplicate ? state.pageIndex : 0 })),
    on(TicketsActions.closeTicket, TicketsActions.deleteTicket, TicketsActions.approveTicket, TicketsActions.rejectTicket, (state: TicketsState): TicketsState => ({ ...state, mutating: true, mutationError: null })),
    on(TicketsActions.reviewTicketSuccess, (state: TicketsState, { ticket }: { ticket: TicketDetail }): TicketsState => ({ ...state, mutating: false, submitResult: state.submitResult?.id === ticket.id ? ticket : state.submitResult, detail: ticket, tickets: state.tickets.map((item: Ticket): Ticket => item.id === ticket.id ? ticket : item) })),
    on(TicketsActions.closeTicketSuccess, (state: TicketsState, { ticket }: { ticket: TicketDetail }): TicketsState => ({ ...state, mutating: false, submitResult: state.submitResult?.id === ticket.id ? ticket : state.submitResult, detail: ticket, tickets: state.tickets.map((item: Ticket): Ticket => item.id === ticket.id ? ticket : item) })),
    on(TicketsActions.deleteTicketSuccess, (state: TicketsState, { id }: { id: string }): TicketsState => ({ ...state, mutating: false, detail: null, tickets: state.tickets.filter((item: Ticket): boolean => item.id !== id) })),
    on(TicketsActions.ticketMutationFailure, (state: TicketsState, { message }: { message: string }): TicketsState => ({ ...state, mutating: false, mutationError: message })),
  ),
});
