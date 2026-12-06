import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { Store } from '@ngrx/store';
import { TicketPriority } from '../../models/ticket.model';
import { setPage, setPriority, setSearch } from '../../+state/tickets.actions';
import { ticketsFeature } from '../../+state/tickets.reducer';
import { selectFilteredTickets, selectPageTickets, selectTicketStats } from '../../+state/tickets.selectors';

@Component({
  selector: 'app-ticket-list',
  imports: [FormsModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatPaginatorModule],
  templateUrl: './ticket-list.component.html',
  styleUrl: './ticket-list.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TicketListComponent {
  private readonly store: Store = inject(Store);
  protected readonly stats = this.store.selectSignal(selectTicketStats);
  protected readonly filtered = this.store.selectSignal(selectFilteredTickets);
  protected readonly page = this.store.selectSignal(selectPageTickets);
  protected readonly search = this.store.selectSignal(ticketsFeature.selectSearch);
  protected readonly priority = this.store.selectSignal(ticketsFeature.selectPriority);
  protected readonly pageIndex = this.store.selectSignal(ticketsFeature.selectPageIndex);
  protected readonly error = this.store.selectSignal(ticketsFeature.selectError);
  protected readonly listView = signal<boolean>(false);
  protected readonly priorityLabel: Record<TicketPriority, string> = { High: 'MAGAS', Critical: 'KRITIKUS', Medium: 'KÖZEPES', Low: 'ALACSONY' };

  protected setSearch(value: string): void { this.store.dispatch(setSearch({ search: value })); }
  protected setPriority(value: TicketPriority | 'ALL'): void { this.store.dispatch(setPriority({ priority: value })); }
  protected setPage(event: PageEvent): void { this.store.dispatch(setPage({ pageIndex: event.pageIndex })); }
  protected setView(listView: boolean): void { this.listView.set(listView); }
}
