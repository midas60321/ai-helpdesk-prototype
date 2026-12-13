import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, Signal, signal, WritableSignal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { applyEach, form, FormField, maxLength, pattern, required } from '@angular/forms/signals';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { ClassificationExample, PriorityMatrix, PriorityMatrixResponse, TicketPriority } from '../../models/ticket.model';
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
  private readonly model: WritableSignal<PriorityMatrix> = signal({ priorities: [], autoApprovePhysicalIncidents: false, examples: [] });
  private readonly baseline: WritableSignal<string> = signal('');
  protected readonly matrixForm = form(this.model, matrix => {
    applyEach(matrix.examples, example => {
      required(example.scenario);
      maxLength(example.scenario, 200);
      pattern(example.scenario, /\S/);
    });
  });
  protected readonly changed: Signal<boolean> = computed(() => JSON.stringify(this.model()) !== this.baseline());
  protected readonly examples: Signal<ClassificationExample[]> = computed(() => this.model().examples);
  protected readonly examplesValid: Signal<boolean> = computed(() => !this.matrixForm.examples().invalid());
  protected readonly impactLabels: readonly string[] = ['Individual', 'Department', 'Organization'];
  protected readonly urgencyLabels: readonly string[] = ['Low', 'Medium', 'High'];
  protected readonly priorityOptions: readonly TicketPriority[] = ['Low', 'Medium', 'High', 'Critical'];
  protected readonly loaded: WritableSignal<boolean> = signal(false);
  protected readonly supportsExamples: WritableSignal<boolean> = signal(false);
  protected readonly busy: WritableSignal<boolean> = signal(false);
  protected readonly error: WritableSignal<string> = signal('');
  protected readonly saved: WritableSignal<boolean> = signal(false);

  ngOnInit(): void { this.load(); }

  protected addExample(): void {
    if (this.busy() || !this.supportsExamples() || this.examples().length >= 10) return;
    this.model.update(matrix => ({ ...matrix, examples: [...matrix.examples, { scenario: '', impact: 'Individual', urgency: 'Low' }] }));
  }

  protected removeExample(index: number): void {
    if (this.busy()) return;
    this.model.update(matrix => ({ ...matrix, examples: matrix.examples.filter((_, position) => position !== index) }));
  }

  protected load(): void {
    this.busy.set(true);
    this.error.set('');
    this.api.getPriorityMatrix().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (matrix: PriorityMatrixResponse): void => {
        this.setSavedMatrix(matrix);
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
    if (!this.loaded() || this.busy() || !this.supportsExamples() || !this.changed() || !this.examplesValid()) return;
    this.busy.set(true);
    this.saved.set(false);
    this.error.set('');
    this.api.savePriorityMatrix(this.model()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (matrix: PriorityMatrixResponse): void => {
        this.setSavedMatrix(matrix);
        this.saved.set(this.supportsExamples());
        this.busy.set(false);
      },
      error: (error: unknown): void => {
        this.error.set(error instanceof HttpErrorResponse && error.status === 400 && typeof error.error?.title === 'string'
          ? error.error.title : 'The priority matrix could not be saved.');
        this.busy.set(false);
      },
    });
  }

  private setSavedMatrix(response: PriorityMatrixResponse): void {
    this.supportsExamples.set(Array.isArray(response.examples));
    const matrix: PriorityMatrix = { ...response, examples: this.supportsExamples() ? response.examples! : [] };
    this.matrixForm().reset(matrix);
    this.baseline.set(JSON.stringify(matrix));
  }
}
