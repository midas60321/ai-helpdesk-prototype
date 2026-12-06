export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type TicketStatus = 'Created' | 'Processing' | 'NeedsHumanReview' | 'Failed';

export interface Ticket {
  id: string;
  title: string;
  category: string | null;
  priority: TicketPriority | null;
  status: TicketStatus;
  externalTicketId?: string;
  summary?: string;
  suggestedSolution?: string;
  priorityReason?: string;
  businessImpact?: string;
  urgency?: string;
  requiresHumanReview?: boolean;
}

export interface CreateTicketRequest {
  reporterName: string;
  reporterEmail: string;
  location: string;
  title: string;
  description: string;
  idempotencyKey: string;
}

export interface TicketPage { items: Ticket[]; total: number; page: number; pageSize: number; }
