export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type TicketStatus = 'Created' | 'Processing' | 'NeedsHumanReview' | 'Failed' | 'Closed' | 'Rejected';
export type TicketAnalysisProvider = 'Unknown' | 'Mock' | 'LegacyExternal' | 'Cloudflare' | 'LocalFallback' | 'PhysicalIncidentRule';

export interface PriorityMatrix {
  priorities: TicketPriority[];
  autoApprovePhysicalIncidents: boolean;
  examples: ClassificationExample[];
}

export type PriorityMatrixResponse = Omit<PriorityMatrix, 'examples'> & { examples?: ClassificationExample[] };

export interface ClassificationExample {
  scenario: string;
  impact: 'Individual' | 'Department' | 'Organization';
  urgency: 'Low' | 'Medium' | 'High';
}

export interface Ticket {
  createdAt?: string;
  notificationStatus?: "NotSent" | "Sent" | "Failed" | "Skipped";
  notificationUpdatedAt?: string;
  id: string;
  title: string;
  category: string | null;
  priority: TicketPriority | null;
  status: TicketStatus;
  analysisProvider: TicketAnalysisProvider;
  externalTicketId?: string;
  summary?: string;
  suggestedSolution?: string;
  priorityReason?: string;
  businessImpact?: string;
  urgency?: string;
  requiresHumanReview?: boolean;
}

export interface TicketDetail extends Ticket {
  reporterName: string;
  reporterEmail: string;
  location: string;
  description: string;
  createdAt: string;
  updatedAt: string;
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
export interface ApiHealth { status: string; aiProvider: 'Mock' | 'Cloudflare'; aiConfigured: boolean; }
