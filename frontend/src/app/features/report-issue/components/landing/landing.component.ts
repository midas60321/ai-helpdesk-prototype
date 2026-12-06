import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { Store } from '@ngrx/store';
import { loadTickets } from '../../+state/tickets.actions';
import { MatButtonModule } from '@angular/material/button';
import { TicketListComponent } from '../ticket-list/ticket-list.component';
import { ReportFormComponent } from '../report-form/report-form.component';

@Component({
  selector: 'app-landing',
  imports: [MatButtonModule, TicketListComponent, ReportFormComponent],
  templateUrl: './landing.component.html',
  styleUrl: './landing.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingComponent implements OnInit {
  private readonly store: Store = inject(Store);
  protected readonly formOpen = signal<boolean>(false);
  ngOnInit(): void { this.store.dispatch(loadTickets()); }
  protected openForm(): void { this.formOpen.set(true); }
  protected closeForm(): void { this.formOpen.set(false); }
}
