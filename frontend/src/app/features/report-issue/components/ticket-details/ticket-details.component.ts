import { ChangeDetectionStrategy, Component, inject, OnInit } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Store } from '@ngrx/store';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { approveTicket, closeTicket, deleteTicket, loadTicketDetail, rejectTicket } from '../../+state/tickets.actions';
import { ticketsFeature } from '../../+state/tickets.reducer';
import { TicketAnalysisProvider, TicketPriority } from '../../models/ticket.model';

@Component({
  selector: 'app-ticket-details',
  imports: [DatePipe, RouterLink, MatButtonModule, MatCardModule, MatProgressSpinnerModule],
  templateUrl: './ticket-details.component.html',
  styleUrl: './ticket-details.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TicketDetailsComponent implements OnInit {
  private readonly route: ActivatedRoute = inject(ActivatedRoute);
  private readonly store: Store = inject(Store);
  protected readonly ticket = this.store.selectSignal(ticketsFeature.selectDetail);
  protected readonly loading = this.store.selectSignal(ticketsFeature.selectDetailLoading);
  protected readonly error = this.store.selectSignal(ticketsFeature.selectDetailError);
  protected readonly mutating = this.store.selectSignal(ticketsFeature.selectMutating);
  protected readonly mutationError = this.store.selectSignal(ticketsFeature.selectMutationError);
  protected readonly priorityLabel: Record<TicketPriority, string> = { Low: 'Alacsony', Medium: 'Közepes', High: 'Magas', Critical: 'Kritikus' };
  protected readonly categoryLabel: Record<string, string> = { Other: 'Egyéb', Network: 'Hálózat', Hardware: 'Hardver', AccessManagement: 'Jogosultságkezelés', ItSecurity: 'IT-biztonság', Software: 'Szoftver' };
  protected readonly impactLabel: Record<string, string> = { Individual: 'Egyéni', Department: 'Osztályszintű', Organization: 'Vállalati' };
  protected readonly urgencyLabel: Record<string, string> = { Low: 'Alacsony', Medium: 'Közepes', High: 'Magas' };
  protected readonly providerLabel: Record<TicketAnalysisProvider, string> = { Unknown: 'Korábbi jegy – nem rögzített', Mock: 'Helyi szabályalapú elemző', LegacyExternal: 'Korábbi külső AI', Cloudflare: 'Cloudflare AI', LocalFallback: 'Helyi tartalék elemzés', PhysicalIncidentRule: 'Physical incident rule' };

  ngOnInit(): void {
    const id: string | null = this.route.snapshot.paramMap.get('id');
    if (id) this.store.dispatch(loadTicketDetail({ id }));
  }

  protected close(id: string): void {
    if (window.confirm('Biztosan lezárod ezt a hibajegyet?')) this.store.dispatch(closeTicket({ id }));
  }

  protected approve(id: string): void {
    if (window.confirm('Jóváhagyod a javaslatot és létrehozod a szimulált TOPdesk jegyet?')) this.store.dispatch(approveTicket({ id }));
  }

  protected reject(id: string): void {
    if (window.confirm('Elutasítod ezt a bejelentést?')) this.store.dispatch(rejectTicket({ id }));
  }

  protected delete(id: string): void {
    if (window.confirm('Biztosan végleg törlöd ezt a hibajegyet?')) this.store.dispatch(deleteTicket({ id }));
  }
}
