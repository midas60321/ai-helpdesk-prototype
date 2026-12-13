import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Store } from '@ngrx/store';
import { loadHealth, loadTickets } from '../../+state/tickets.actions';
import { ticketsFeature } from '../../+state/tickets.reducer';
import { MatButtonModule } from '@angular/material/button';

import { TicketListComponent } from '../ticket-list/ticket-list.component';
import { ReportFormComponent } from '../report-form/report-form.component';

@Component({
  selector: 'app-landing',
  imports: [RouterLink, MatButtonModule, TicketListComponent, ReportFormComponent],
  templateUrl: './landing.component.html',
  styleUrl: './landing.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingComponent implements OnInit {
  private readonly store: Store = inject(Store);
  protected readonly formOpen = signal<boolean>(false);
  protected readonly health = this.store.selectSignal(ticketsFeature.selectHealth);
  protected readonly notificationsOpen = signal(false);
  protected readonly tickets = this.store.selectSignal(ticketsFeature.selectTickets);
  protected readonly seen = signal<string[]>(this.readSeen());
  protected readonly notifications = computed(() => [...this.tickets()].sort((a, b) => (b.createdAt || "").localeCompare(a.createdAt || "")).slice(0, 20));
  protected readonly unreadCount = computed(() => this.tickets().filter(ticket => !this.seen().includes(ticket.id)).length);
  protected readonly mailLabels: Record<string, string> = { NotSent: 'E-mail: még nincs elküldve', Sent: 'E-mail: SMTP-nek átadva', Failed: 'E-mail: küldési hiba', Skipped: 'E-mail: nincs SMTP beállítva' };
  private readonly destroyRef = inject(DestroyRef);
  private readSeen(): string[] { try { const value: unknown = JSON.parse(localStorage.getItem('helpdesk-seen') || '[]'); return Array.isArray(value) ? value.filter((id: unknown): id is string => typeof id === 'string') : []; } catch { return []; } }
  protected toggleNotifications(): void {
    this.notificationsOpen.update(value => !value);
    if (this.notificationsOpen()) {
      const ids: string[] = [...new Set([...this.seen(), ...this.tickets().map(ticket => ticket.id)])].slice(-500);
      this.seen.set(ids);
      try { localStorage.setItem('helpdesk-seen', JSON.stringify(ids)); } catch { /* Browser storage is optional. */ }
    }
  }
  ngOnInit(): void {
    this.store.dispatch(loadTickets()); this.store.dispatch(loadHealth());
    const timer: ReturnType<typeof setInterval> = setInterval(() => this.store.dispatch(loadTickets()), 15000);
    this.destroyRef.onDestroy(() => clearInterval(timer));
  }
  protected openForm(): void { this.formOpen.set(true); }
  protected closeForm(): void { this.formOpen.set(false); }
}
