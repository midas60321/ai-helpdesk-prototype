import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { appConfig } from './app.config';

describe('Helpdesk routes', () => {
  it('opens the matrix independently and loads ticket data on the overview', async () => {
    TestBed.configureTestingModule({
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });
    const http: HttpTestingController = TestBed.inject(HttpTestingController);
    const harness: RouterTestingHarness = await RouterTestingHarness.create('/priority-matrix');
    const api: string = 'http://127.0.0.1:5099/api';
    http.expectOne(`${api}/priority-matrix`).flush({
      priorities: ['Low', 'Low', 'Medium', 'Medium', 'Medium', 'High', 'Medium', 'High', 'Critical'],
      autoApprovePhysicalIncidents: true,
      examples: [],
    });
    http.expectNone(`${api}/tickets?pageSize=100`);
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe('Priority matrix');

    await harness.navigateByUrl('/');
    http.expectOne(`${api}/tickets?pageSize=100`).flush({ items: [], total: 0, page: 1, pageSize: 100 });
    http.expectOne(`${api}/health`).flush({ status: 'ok', aiProvider: 'Mock', aiConfigured: true });
    expect(harness.routeNativeElement?.querySelector('app-report-form')).toBeNull();
    const newTicket: HTMLButtonElement = harness.routeNativeElement!.querySelector('button.new-ticket-button')!;
    newTicket.click();
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement?.querySelector('app-report-form')).toBeTruthy();
    http.verify();
  });
});
