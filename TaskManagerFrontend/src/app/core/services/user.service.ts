import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { UserResponse, CreateUser, UpdateUser, UserSummary, UserStats, PagedResult } from '../models';

@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly apiUrl = `${environment.apiUrl}/users`;

  constructor(private http: HttpClient) {}

  getUsers(): Observable<UserResponse[]> {
    return this.http.get<UserResponse[]>(this.apiUrl);
  }

  getUser(id: number): Observable<UserResponse> {
    return this.http.get<UserResponse>(`${this.apiUrl}/${id}`);
  }

  createUser(user: CreateUser): Observable<{ message: string; userId: number }> {
    return this.http.post<{ message: string; userId: number }>(this.apiUrl, user);
  }

  updateUser(id: number, user: UpdateUser): Observable<{ message: string }> {
    return this.http.patch<{ message: string }>(`${this.apiUrl}/${id}`, user);
  }

  deleteUser(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.apiUrl}/${id}`);
  }

  getUserStats(id: number): Observable<UserStats> {
    return this.http.get<UserStats>(`${this.apiUrl}/${id}/stats`);
  }

  getSummary(): Observable<UserSummary> {
    return this.http.get<UserSummary>(`${this.apiUrl}/summary`);
  }

  filterUsers(filters: { role?: string; isActive?: boolean; isFirstTimeLogin?: boolean; search?: string; page?: number; pageSize?: number; sortColumn?: string; sortDirection?: string }): Observable<PagedResult<UserResponse>> {
    let params = new HttpParams();
    if (filters.role) params = params.set('role', filters.role);
    if (filters.isActive !== undefined) params = params.set('isActive', String(filters.isActive));
    if (filters.isFirstTimeLogin !== undefined) params = params.set('isFirstTimeLogin', String(filters.isFirstTimeLogin));
    if (filters.search) params = params.set('search', filters.search);
    if (filters.page) params = params.set('page', String(filters.page));
    if (filters.pageSize) params = params.set('pageSize', String(filters.pageSize));
    if (filters.sortColumn) params = params.set('sortColumn', filters.sortColumn);
    if (filters.sortDirection) params = params.set('sortDirection', filters.sortDirection);
    return this.http.get<PagedResult<UserResponse>>(`${this.apiUrl}/menu`, { params });
  }

  getMentionableUsers(): Observable<{ id: number; fullName: string }[]> {
    return this.http.get<{ id: number; fullName: string }[]>(`${this.apiUrl}/mentionable`);
  }
}
