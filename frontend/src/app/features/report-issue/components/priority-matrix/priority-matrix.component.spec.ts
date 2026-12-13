import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { PriorityMatrix } from '../../models/ticket.model';
import { TicketsApiService } from '../../services/tickets-api.service';
import { PriorityMatrixComponent } from './priority-matrix.component';

describe('Priority matrix editor', () => {
  it('saves an edited cell and physical incident approval setting', async () => {
    const initial: PriorityMatrix = {
      priorities: ['Low', 'Low', 'Medium', 'Medium', 'Medium', 'High', 'Medium', 'High', 'Critical'],
      autoApprovePhysicalIncidents: true,
    };
    const save = vi.fn((matrix: PriorityMatrix) => of(matrix));
    TestBed.configureTestingModule({
      imports: [PriorityMatrixComponent],
      providers: [
        provideRouter([]),
        { provide: TicketsApiService, useValue: { getPriorityMatrix: () => of(initial), savePriorityMatrix: save } },
      ],
    });
    const fixture: ComponentFixture<PriorityMatrixComponent> = TestBed.createComponent(PriorityMatrixComponent);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const priority: HTMLSelectElement = element.querySelector('select')!;
    const autoApprove: HTMLInputElement = element.querySelector('input[type="checkbox"]')!;
    expect(priority.value).toBe('Low');
    expect(autoApprove.checked).toBe(true);

    priority.value = 'High';
    priority.dispatchEvent(new Event('input', { bubbles: true }));
    priority.dispatchEvent(new Event('change', { bubbles: true }));
    autoApprove.click();
    await fixture.whenStable();
    element.querySelector('button[type="submit"]')!.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    await fixture.whenStable();

    expect(save).toHaveBeenCalledExactlyOnceWith({
      priorities: ['High', ...initial.priorities.slice(1)],
      autoApprovePhysicalIncidents: false,
    });
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Priority matrix saved');
  });
});
