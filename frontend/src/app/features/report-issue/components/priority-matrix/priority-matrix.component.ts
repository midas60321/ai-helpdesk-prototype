import { ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal, WritableSignal } from '@angular/core';
import { form, FormField } from '@angular/forms/signals';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { PriorityMatrix, TicketPriority } from '../../models/ticket.model';
import { TicketsApiService } from '../../services/tickets-api.service';

@Component({
  imports: [FormField, MatButtonModule, RouterLink],
  templateUrl: './priority-matrix.component.html',
  styleUrl: './priority-matrix.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PriorityMatrixComponent implements OnInit {
  private readonly api: TicketsApiService = inject(TicketsApiService);
  private readonly destroyRef: DestroyRef = inject(DestroyRef);
  private readonly model: WritableSignal<PriorityMatrix> = signal({ priorities: [], autoApprovePhysicalIncidents: false });
  protected readonly matrixForm = form(this.model);
  protected readonly impactLabels: readonly string[] = ['Individual', 'Department', 'Organization'];
  protected readonly urgencyLabels: readonly string[] = ['Low', 'Medium', 'High'];
  protected readonly priorityOptions: readonly TicketPriority[] = ['Low', 'Medium', 'High', 'Critical'];
  protected readonly loaded: WritableSignal<boolean> = signal(false);
  protected readonly busy: WritableSignal<boolean> = signal(false);
  protected readonly error: WritableSignal<string> = signal('');
  protected readonly saved: WritableSignal<boolean> = signal(false);

  ngOnInit(): void { this.load(); }

  protected load(): void {
    this.busy.set(true);
    this.error.set('');
    this.api.getPriorityMatrix().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (matrix: PriorityMatrix): void => {
        this.matrixForm().reset(matrix);
        this.loaded.set(true);
        this.busy.set(false);
      },
      error: (): void => {
        this.error.set('The priority matrix could not be loaded.');
        this.busy.set(false);
      },
    });
  }

  protected save(event: SubmitEvent): void {
    event.preventDefault();
    if (!this.loaded() || this.busy() || !this.matrixForm().dirty()) return;
    this.busy.set(true);
    this.saved.set(false);
    this.error.set('');
    this.api.savePriorityMatrix(this.model()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (matrix: PriorityMatrix): void => {
        this.matrixForm().reset(matrix);
        this.saved.set(true);
        this.busy.set(false);
      },
      error: (): void => {
        this.error.set('The priority matrix could not be saved.');
        this.busy.set(false);
      },
    });
  }
}
