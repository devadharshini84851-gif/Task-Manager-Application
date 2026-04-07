import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { TaskDto, TaskSummary, UpdateTask, CreateTask, PagedResult } from '../models';

@Injectable({ providedIn: 'root' })
export class TaskService {
  private readonly apiUrl = `${environment.apiUrl}/tasks`;
  private readonly usersUrl = `${environment.apiUrl}/users`;

  constructor(private http: HttpClient) {}

  getTasks(): Observable<TaskDto[]> {
    return this.http.get<TaskDto[]>(this.apiUrl);
  }

  getTask(id: number): Observable<TaskDto> {
    return this.http.get<TaskDto>(`${this.apiUrl}/${id}`);
  }

  createTask(task: CreateTask): Observable<{ message: string; taskId: number }> {
    return this.http.post<{ message: string; taskId: number }>(this.apiUrl, task);
  }

  updateTask(id: number, data: UpdateTask): Observable<{ message: string }> {
    return this.http.patch<{ message: string }>(`${this.apiUrl}/${id}`, data);
  }

  deleteTask(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.apiUrl}/${id}`);
  }

  getTaskLogs(taskId: number): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/${taskId}/logs`);
  }

  getSummary(): Observable<TaskSummary> {
    return this.http.get<TaskSummary>(`${this.apiUrl}/summary`);
  }

  filterTasks(filters: { priority?: string; status?: string; search?: string; page?: number; pageSize?: number; sortColumn?: string; sortDirection?: string; fromDate?: string; toDate?: string }): Observable<PagedResult<TaskDto>> {
    let params = new HttpParams();
    if (filters.priority) params = params.set('priority', filters.priority);
    if (filters.status) params = params.set('status', filters.status);
    if (filters.search) params = params.set('search', filters.search);
    if (filters.page) params = params.set('page', String(filters.page));
    if (filters.pageSize) params = params.set('pageSize', String(filters.pageSize));
    if (filters.sortColumn) params = params.set('sortColumn', filters.sortColumn);
    if (filters.sortDirection) params = params.set('sortDirection', filters.sortDirection);
    if (filters.fromDate) params = params.set('fromDate', filters.fromDate);
    if (filters.toDate) params = params.set('toDate', filters.toDate);
    return this.http.get<PagedResult<TaskDto>>(`${this.apiUrl}/menu`, { params });
  }

  getAssignees(): Observable<any[]> {
    return this.http.get<any[]>(`${this.usersUrl}/assignees`);
  }
}
