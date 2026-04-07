import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LogResponse, LogSummary, PagedResult } from '../models';

@Injectable({ providedIn: 'root' })
export class LogService {
  private readonly apiUrl = `${environment.apiUrl}/logs`;

  constructor(private http: HttpClient) {}

  getLogs(): Observable<LogResponse[]> {
    return this.http.get<LogResponse[]>(this.apiUrl);
  }

  getLog(id: number): Observable<LogResponse> {
    return this.http.get<LogResponse>(`${this.apiUrl}/${id}`);
  }

  getSummary(): Observable<LogSummary> {
    return this.http.get<LogSummary>(`${this.apiUrl}/summary`);
  }

  filterLogs(filters: { actiontype?: string; previoustatus?: string; currentstatus?: string; search?: string; page?: number; pageSize?: number; sortColumn?: string; sortDirection?: string }): Observable<PagedResult<LogResponse>> {
    let params = new HttpParams();
    if (filters.actiontype) params = params.set('actiontype', filters.actiontype);
    if (filters.previoustatus) params = params.set('previoustatus', filters.previoustatus);
    if (filters.currentstatus) params = params.set('currentstatus', filters.currentstatus);
    if (filters.search) params = params.set('search', filters.search);
    if (filters.page) params = params.set('page', String(filters.page));
    if (filters.pageSize) params = params.set('pageSize', String(filters.pageSize));
    if (filters.sortColumn) params = params.set('sortColumn', filters.sortColumn);
    if (filters.sortDirection) params = params.set('sortDirection', filters.sortDirection);
    return this.http.get<PagedResult<LogResponse>>(`${this.apiUrl}/menu`, { params });
  }
}
