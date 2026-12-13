import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiHealth, CreateTicketRequest, PriorityMatrix, PriorityMatrixResponse, Ticket, TicketDetail, TicketPage } from '../models/ticket.model';

@Injectable({ providedIn: 'root' })
export class TicketsApiService {
  private readonly http: HttpClient = inject(HttpClient);
  private readonly apiUrl = 'http://127.0.0.1:5099/api/tickets';
  private readonly matrixUrl: string = 'http://127.0.0.1:5099/api/priority-matrix';

  getPriorityMatrix(): Observable<PriorityMatrixResponse> { return this.http.get<PriorityMatrixResponse>(this.matrixUrl); }
  savePriorityMatrix(matrix: PriorityMatrix): Observable<PriorityMatrixResponse> { return this.http.put<PriorityMatrixResponse>(this.matrixUrl, matrix); }
  list(): Observable<TicketPage> { return this.http.get<TicketPage>(`${this.apiUrl}?pageSize=100`); }
  health(): Observable<ApiHealth> { return this.http.get<ApiHealth>('http://127.0.0.1:5099/api/health'); }
  detail(id: string): Observable<TicketDetail> { return this.http.get<TicketDetail>(`${this.apiUrl}/${encodeURIComponent(id)}`); }
  create(request: CreateTicketRequest): Observable<HttpResponse<Ticket>> { return this.http.post<Ticket>(this.apiUrl, request, { observe: 'response' }); }
  close(id: string): Observable<TicketDetail> { return this.http.post<TicketDetail>(`${this.apiUrl}/${encodeURIComponent(id)}/close`, {}); }
  approve(id: string): Observable<TicketDetail> { return this.http.post<TicketDetail>(`${this.apiUrl}/${encodeURIComponent(id)}/approve`, {}); }
  reject(id: string): Observable<TicketDetail> { return this.http.post<TicketDetail>(`${this.apiUrl}/${encodeURIComponent(id)}/reject`, {}); }
  delete(id: string): Observable<void> { return this.http.delete<void>(`${this.apiUrl}/${encodeURIComponent(id)}`); }
}
