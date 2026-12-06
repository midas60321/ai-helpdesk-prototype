import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { form, FormField, maxLength, pattern, required } from '@angular/forms/signals';
import { Store } from '@ngrx/store';
import { submitTicket } from '../../+state/tickets.actions';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';

@Component({
  selector: 'app-report-form',
  imports: [FormField, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule],
  templateUrl: './report-form.component.html',
  styleUrl: './report-form.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReportFormComponent {
  readonly closed = output<void>();
  private readonly store: Store = inject(Store);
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
    if (this.ticketForm().invalid()) return;
    this.store.dispatch(submitTicket({ request: { ...this.model(), idempotencyKey: crypto.randomUUID() } }));
    this.closed.emit();
  }
  protected close(): void { this.closed.emit(); }
}
