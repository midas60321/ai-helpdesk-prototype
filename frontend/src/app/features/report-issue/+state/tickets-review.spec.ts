import { describe, expect, it } from 'vitest';
import { ticketsFeature } from './tickets.reducer';
import { reviewTicketSuccess, submitTicketSuccess, ticketMutationFailure } from './tickets.actions';
import { TicketDetail } from '../models/ticket.model';

const pending: TicketDetail = {
  id: 'demo', title: 'Printer', category: 'Hardware', priority: 'Low',
  status: 'NeedsHumanReview', analysisProvider: 'OpenRouter', requiresHumanReview: true,
  summary: 'Printer issue', suggestedSolution: 'Check the printer',
  reporterName: 'Demo', reporterEmail: 'demo@example.test', location: 'Demo',
  description: 'Fictional issue', createdAt: '', updatedAt: '',
};

describe('Submission review result', () => {
  it('updates the visible submission with the external ID after approval', () => {
    const state = ticketsFeature.reducer(undefined, submitTicketSuccess({ ticket: pending, duplicate: false }));
    const approved: TicketDetail = { ...pending, status: 'Created', requiresHumanReview: false, externalTicketId: 'HD-DEMO' };
    const next = ticketsFeature.reducer(state, reviewTicketSuccess({ ticket: approved }));
    expect(next.submitResult?.externalTicketId).toBe('HD-DEMO');
    expect(next.tickets[0].status).toBe('Created');
  });

  it('keeps the assessment after an approval failure for retry', () => {
    const state = ticketsFeature.reducer(undefined, submitTicketSuccess({ ticket: pending, duplicate: false }));
    const next = ticketsFeature.reducer(state, ticketMutationFailure({ message: 'Unavailable' }));
    expect(next.submitResult).toEqual(pending);
    expect(next.mutating).toBe(false);
    expect(next.mutationError).toBe('Unavailable');
  });

  it('shows rejection in the submission without an external ticket', () => {
    const state = ticketsFeature.reducer(undefined, submitTicketSuccess({ ticket: pending, duplicate: false }));
    const next = ticketsFeature.reducer(state, reviewTicketSuccess({ ticket: { ...pending, status: 'Rejected', requiresHumanReview: false } }));
    expect(next.submitResult?.status).toBe('Rejected');
    expect(next.submitResult?.externalTicketId).toBeUndefined();
  });
});