import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LoginRequest, LoginResponse, ChangePasswordRequest } from '../models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly apiUrl = `${environment.apiUrl}/auth`;
  private readonly tokenKey = 'tm_token';
  private readonly userKey = 'tm_user';

  private loggedIn$ = new BehaviorSubject<boolean>(this.hasToken());

  constructor(private http: HttpClient) {}

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.apiUrl}/login`, request).pipe(
      tap(response => {
        localStorage.setItem(this.tokenKey, response.token);
        localStorage.setItem(this.userKey, JSON.stringify({
          userId: response.userId,
          email: response.email,
          role: response.role,
          firstTimeLogin: response.firstTimeLogin
        }));
        this.loggedIn$.next(true);
      })
    );
  }

  changePassword(request: ChangePasswordRequest): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.apiUrl}/change-password`, request).pipe(
      tap(() => {
        const user = this.getUser();
        if (user) {
          user.firstTimeLogin = false;
          localStorage.setItem(this.userKey, JSON.stringify(user));
        }
      })
    );
  }

  logout(): void {
    localStorage.removeItem(this.tokenKey);
    localStorage.removeItem(this.userKey);
    this.loggedIn$.next(false);
  }

  getToken(): string | null {
    return localStorage.getItem(this.tokenKey);
  }

  getUser(): { userId: number; email: string; role: string; firstTimeLogin: boolean } | null {
    const data = localStorage.getItem(this.userKey);
    return data ? JSON.parse(data) : null;
  }

  isLoggedIn(): boolean {
    return this.hasToken();
  }

  get isLoggedIn$(): Observable<boolean> {
    return this.loggedIn$.asObservable();
  }

  isAdmin(): boolean {
    return this.getUser()?.role === 'Admin';
  }

  isCreator(): boolean {
    return this.getUser()?.role === 'Creator';
  }

  isAssignee(): boolean {
    return this.getUser()?.role === 'Assignee';
  }

  isFirstTimeLogin(): boolean {
    return this.getUser()?.firstTimeLogin === true;
  }

  private hasToken(): boolean {
    return !!localStorage.getItem(this.tokenKey);
  }
}
