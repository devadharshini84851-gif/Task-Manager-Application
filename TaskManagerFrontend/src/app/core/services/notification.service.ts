import { Injectable, OnDestroy } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, Subject } from 'rxjs';
import * as signalR from '@microsoft/signalr';
import { environment } from '../../../environments/environment';
import { NotificationItem } from '../models';

@Injectable({ providedIn: 'root' })
export class NotificationService implements OnDestroy {
  private readonly apiUrl = `${environment.apiUrl}/notifications`;
  private hubConnection: signalR.HubConnection | null = null;

  private notificationsSubject = new BehaviorSubject<NotificationItem[]>([]);
  notifications$ = this.notificationsSubject.asObservable();

  private unreadCountSubject = new BehaviorSubject<number>(0);
  unreadCount$ = this.unreadCountSubject.asObservable();

  private taskDataChangedSubject = new Subject<void>();
  taskDataChanged$ = this.taskDataChangedSubject.asObservable();

  private userDataChangedSubject = new Subject<void>();
  userDataChanged$ = this.userDataChangedSubject.asObservable();

  private reportDataChangedSubject = new Subject<void>();
  reportDataChanged$ = this.reportDataChangedSubject.asObservable();

  constructor(private http: HttpClient) {}

  startConnection(token: string): void {
    if (this.hubConnection) return;

    const hubUrl = environment.production
      ? '/hubs/notifications'
      : environment.apiUrl.replace('/api', '/hubs/notifications');

    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl, { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .build();

    this.hubConnection.on('ReceiveNotification', (notification: NotificationItem) => {
      const current = this.notificationsSubject.value;
      this.notificationsSubject.next([notification, ...current]);
      this.unreadCountSubject.next(this.unreadCountSubject.value + 1);
    });

    this.hubConnection.on('TaskDataChanged', () => {
      this.taskDataChangedSubject.next();
    });

    this.hubConnection.on('UserDataChanged', () => {
      this.userDataChangedSubject.next();
    });

    this.hubConnection.on('ReportDataChanged', () => {
      this.reportDataChangedSubject.next();
    });

    this.hubConnection
      .start()
      .then(() => {
        this.loadNotifications();
        this.loadUnreadCount();
      })
      .catch(err => console.error('SignalR connection error:', err));
  }

  stopConnection(): void {
    if (this.hubConnection) {
      this.hubConnection.stop();
      this.hubConnection = null;
    }
    this.notificationsSubject.next([]);
    this.unreadCountSubject.next(0);
  }

  loadNotifications(): void {
    this.http.get<NotificationItem[]>(this.apiUrl).subscribe({
      next: items => this.notificationsSubject.next(items),
      error: () => {}
    });
  }

  loadUnreadCount(): void {
    this.http.get<{ count: number }>(`${this.apiUrl}/unread-count`).subscribe({
      next: result => this.unreadCountSubject.next(result.count),
      error: () => {}
    });
  }

  markAsRead(id: number): Observable<{ message: string }> {
    return this.http.patch<{ message: string }>(`${this.apiUrl}/${id}/read`, {});
  }

  markAllAsRead(): void {
    this.http.patch<{ message: string }>(`${this.apiUrl}/read-all`, {}).subscribe({
      next: () => {
        const updated = this.notificationsSubject.value.map(n => ({ ...n, isRead: true }));
        this.notificationsSubject.next(updated);
        this.unreadCountSubject.next(0);
      }
    });
  }

  ngOnDestroy(): void {
    this.stopConnection();
  }
}
