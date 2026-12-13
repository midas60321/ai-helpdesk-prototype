import { createSelector } from '@ngrx/store';
import { Ticket } from '../models/ticket.model';
import { ticketsFeature } from './tickets.reducer';

export const selectFilteredTickets = createSelector(ticketsFeature.selectTicketsState, (state): Ticket[] => {
  const search: string = state.search.trim().toLocaleLowerCase('hu');
  const rank: Record<string, number> = { Critical: 4, High: 3, Medium: 2, Low: 1 };
  return state.tickets.filter((ticket: Ticket): boolean =>
    (state.priority === 'ALL' || ticket.priority === state.priority) &&
    (!search || `${ticket.id} ${ticket.title} ${ticket.category}`.toLocaleLowerCase('hu').includes(search)),
  ).sort((left: Ticket, right: Ticket): number => (rank[right.priority ?? ''] ?? 0) - (rank[left.priority ?? ''] ?? 0));
});
export const selectPageTickets = createSelector(selectFilteredTickets, ticketsFeature.selectPageIndex, (tickets: Ticket[], pageIndex: number): Ticket[] => tickets.slice(pageIndex * 12, pageIndex * 12 + 12));
export const selectTicketStats = createSelector(ticketsFeature.selectTickets, (tickets: Ticket[]) => ({
  total: tickets.length,
  processing: tickets.filter((ticket: Ticket): boolean => ticket.status === 'Processing' || ticket.status === 'NeedsHumanReview').length,
  high: tickets.filter((ticket: Ticket): boolean => ticket.priority === 'High' || ticket.priority === 'Critical').length,
  created: tickets.filter((ticket: Ticket): boolean => ticket.status === 'Created').length,
}));
