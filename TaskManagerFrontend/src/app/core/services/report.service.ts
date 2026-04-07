import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface ReportResponse {
  id: number;
  type: string;
  referenceId: number;
  filePath: string;
  generatedAt: string;
  generatedByUserId: number;
  generatedByUserName: string;
}

export interface ReportPagedResult {
  items: ReportResponse[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

@Injectable({ providedIn: 'root' })
export class ReportService {
  private readonly apiUrl = `${environment.apiUrl}/reports`;

  constructor(private http: HttpClient) {}

  downloadReport(userColumns?: string[], taskColumns?: string[], logColumns?: string[]): Observable<Blob> {
    let params = new HttpParams();
    params = params.set('userColumns', userColumns && userColumns.length > 0 ? userColumns.join(',') : 'none');
    params = params.set('taskColumns', taskColumns && taskColumns.length > 0 ? taskColumns.join(',') : 'none');
    params = params.set('logColumns', logColumns && logColumns.length > 0 ? logColumns.join(',') : 'none');
    return this.http.get(`${this.apiUrl}/download`, { params, responseType: 'blob' });
  }

  getReports(page: number = 1, pageSize: number = 4): Observable<ReportPagedResult> {
    let params = new HttpParams().set('page', String(page)).set('pageSize', String(pageSize));
    return this.http.get<ReportPagedResult>(this.apiUrl, { params });
  }
}
