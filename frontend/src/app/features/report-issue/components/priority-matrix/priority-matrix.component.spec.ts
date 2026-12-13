import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { PriorityMatrix } from '../../models/ticket.model';
import { TicketsApiService } from '../../services/tickets-api.service';
import { PriorityMatrixComponent } from './priority-matrix.component';

describe('Priority matrix editor', () => {
  it('renders the nine cells when an older backend omits examples', async () => {
    TestBed.configureTestingModule({
      imports: [PriorityMatrixComponent],
      providers: [
        provideRouter([]),
        { provide: TicketsApiService, useValue: { getPriorityMatrix: () => of({
          priorities: ['Low', 'Low', 'Medium', 'Medium', 'Medium', 'High', 'Medium', 'High', 'Critical'],
          autoApprovePhysicalIncidents: true,
        }) } },
      ],
    });
    const fixture: ComponentFixture<PriorityMatrixComponent> = TestBed.createComponent(PriorityMatrixComponent);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    expect(element.querySelectorAll('select')).toHaveLength(9);
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Restart the backend');
    expect(element.querySelector('button[type="submit"]')).toBeNull();
  });

  it('saves an edited cell, physical incident approval setting and new example', async () => {
    const initial: PriorityMatrix = {
      priorities: ['Low', 'Low', 'Medium', 'Medium', 'Medium', 'High', 'Medium', 'High', 'Critical'],
      autoApprovePhysicalIncidents: true,
      examples: [],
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
    const addExample: HTMLButtonElement = [...element.querySelectorAll('button')].find(button => button.textContent.includes('Add example'))!;
    addExample.click();
    await fixture.whenStable();
    const scenario: HTMLInputElement = element.querySelector('#scenario-0')!;
    const submit: HTMLButtonElement = element.querySelector('button[type="submit"]')!;
    expect(submit.disabled).toBe(true);
    scenario.value = 'One spare printer is available.';
    scenario.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();
    submit.click();
    await fixture.whenStable();

    expect(save).toHaveBeenCalledTimes(1);
    expect(JSON.parse(JSON.stringify(save.mock.calls[0][0]))).toEqual({
      priorities: ['High', ...initial.priorities.slice(1)],
      autoApprovePhysicalIncidents: false,
      examples: [{ scenario: 'One spare printer is available.', impact: 'Individual', urgency: 'Low' }],
    });
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Priority matrix saved');
  });
});
