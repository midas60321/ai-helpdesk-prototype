import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Actions, ofType } from '@ngrx/effects';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { RouterLink } from '@angular/router';
import { form, FormField, maxLength, pattern, required } from '@angular/forms/signals';
import { Store } from '@ngrx/store';
import { approveTicket, rejectTicket, resetSubmission, submitTicket, submitTicketSuccess, reviewTicketSuccess } from '../../+state/tickets.actions';
import { ticketsFeature } from '../../+state/tickets.reducer';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';

@Component({
  selector: 'app-report-form',
  imports: [FormField, RouterLink, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatProgressSpinnerModule],
  templateUrl: './report-form.component.html',
  styleUrl: './report-form.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReportFormComponent {
  readonly closed = output<void>();
  private readonly store: Store = inject(Store);
  private readonly actions: Actions = inject(Actions);
  protected readonly submitting = this.store.selectSignal(ticketsFeature.selectSubmitting);
  protected readonly submitError = this.store.selectSignal(ticketsFeature.selectSubmitError);
  protected readonly submitResult = this.store.selectSignal(ticketsFeature.selectSubmitResult);
  protected readonly mutating = this.store.selectSignal(ticketsFeature.selectMutating);
  protected readonly mutationError = this.store.selectSignal(ticketsFeature.selectMutationError);
  protected approve(id: string): void { if (!this.mutating()) this.store.dispatch(approveTicket({ id })); }
  protected reject(id: string): void { if (!this.mutating()) this.store.dispatch(rejectTicket({ id })); }
  protected readonly categoryLabels: Record<string, string> = { Hardware: "Hardver", Network: "Hálózat", Software: "Szoftver", AccessManagement: "Jogosultságkezelés", ItSecurity: "IT-biztonság", Other: "Egyéb" };
  protected readonly priorityLabels: Record<string, string> = { Low: "Alacsony", Medium: "Közepes", High: "Magas", Critical: "Kritikus" };
  protected readonly submitDuplicate = this.store.selectSignal(ticketsFeature.selectSubmitDuplicate);
  constructor() {
    this.store.dispatch(resetSubmission());
    this.actions.pipe(ofType(submitTicketSuccess, reviewTicketSuccess), takeUntilDestroyed()).subscribe(({ ticket }): void => {
      if (ticket.status === "Created" && ticket.externalTicketId) this.closed.emit();
    });
  }
  protected readonly model = signal({ reporterName: '', reporterEmail: '', location: '', title: '', description: '' });
  protected readonly ticketForm = form(this.model, (fields) => {
    required(fields.reporterName);
    pattern(fields.reporterName, /\S/);
    maxLength(fields.reporterName, 100);
    required(fields.reporterEmail);
    pattern(fields.reporterEmail, /^[^\s@]+@[^\s@]+\.[^\s@]+$/);
    maxLength(fields.reporterEmail, 254);
    required(fields.location);
    pattern(fields.location, /\S/);
    maxLength(fields.location, 100);
    required(fields.title);
    pattern(fields.title, /\S/);
    maxLength(fields.title, 150);
    required(fields.description);
    pattern(fields.description, /\S/);
    maxLength(fields.description, 4000);
  });

  protected submit(): void {
    if (this.ticketForm().invalid() || this.submitting() || this.submitResult()) return;
    this.store.dispatch(submitTicket({ request: { ...this.model(), idempotencyKey: crypto.randomUUID() } }));
  }
  protected close(): void { if (!this.submitting() && !this.mutating()) this.closed.emit(); }
}
