import { Component, OnInit, OnDestroy, ChangeDetectorRef, HostListener } from '@angular/core';
import { Router } from '@angular/router';
import { Subscription } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { ThemeService, Theme } from '../../core/services/theme.service';
import { NotificationService } from '../../core/services/notification.service';
import { TaskService } from '../../core/services/task.service';
import { NotificationItem } from '../../core/models';

@Component({
  selector: 'app-creator-layout',
  templateUrl: './layout.component.html',
  styleUrls: ['./layout.component.scss'],
  standalone: false
})
export class LayoutComponent implements OnInit, OnDestroy {
  sidebarCollapsed = true;
  currentTheme: Theme = 'light';
  showNotifications = false;
  showVoiceModal = false;
  taskDetailsText = '';
  notifications: NotificationItem[] = [];
  unreadCount = 0;
  private themeSub!: Subscription;
  private notifSub!: Subscription;
  private countSub!: Subscription;

  constructor(
    private authService: AuthService,
    private themeService: ThemeService,
    private notificationService: NotificationService,
    private taskService: TaskService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.themeSub = this.themeService.currentTheme$.subscribe(
      theme => { this.currentTheme = theme; this.cdr.markForCheck(); }
    );

    const token = this.authService.getToken();
    if (token) {
      this.notificationService.startConnection(token);
    }
    this.notifSub = this.notificationService.notifications$.subscribe(items => {
      this.notifications = items;
      this.cdr.markForCheck();
    });
    this.countSub = this.notificationService.unreadCount$.subscribe(count => {
      this.unreadCount = count;
      this.cdr.markForCheck();
    });
  }

  ngOnDestroy(): void {
    this.themeSub?.unsubscribe();
    this.notifSub?.unsubscribe();
    this.countSub?.unsubscribe();
  }

  toggleNotifications(): void {
    this.showNotifications = !this.showNotifications;
  }

  markAllRead(): void {
    this.notificationService.markAllAsRead();
  }

  markOneRead(n: NotificationItem): void {
    if (!n.isRead) {
      this.notificationService.markAsRead(n.id).subscribe(() => {
        n.isRead = true;
        this.unreadCount = Math.max(0, this.unreadCount - 1);
        this.cdr.markForCheck();
      });
    }
  }

  @HostListener('document:click', ['$event'])
  onDocClick(event: Event): void {
    const target = event.target as HTMLElement;
    if (!target.closest('.notif-wrapper')) {
      this.showNotifications = false;
    }
  }

  toggleTheme(): void {
    this.themeService.toggleTheme();
  }

  logout(): void {
    this.notificationService.stopConnection();
    this.authService.logout();
    this.router.navigate(['/login']);
  }

  onVoiceNavigateToForm(): void {
    this.router.navigate(['/creator/add-task/form']);
  }

  loadTaskDetailsForVoice(): void {
    this.taskService.getSummary().subscribe({
      next: (summary) => {
        this.taskDetailsText = `Task Summary: You have ${summary.totalTasks} total tasks. ${summary.toDoCount} are to do, ${summary.inProgressCount} are in progress, ${summary.doneCount} are done, ${summary.approvedCount} are approved, and ${summary.overdueCount} are overdue.`;
        this.cdr.markForCheck();
      },
      error: () => {
        this.taskDetailsText = 'Unable to load task details.';
        this.cdr.markForCheck();
      }
    });
  }

  getSidebarProfileImage(): string {
    const email = this.authService.getUser()?.email?.toLowerCase();
    if (email === 'jyashwitha@gmail.com') return 'assests/Admin2.png';
    if (email === 'sirivoore@gmail.com') return 'assests/Assginee2.png';
    return 'assests/Creator.png';
  }

  timeAgo(dateStr: string): string {
    const created = new Date(dateStr + '+05:30');
    if (isNaN(created.getTime())) return '';
    const diff = Date.now() - created.getTime();
    if (diff < 0) return 'Just now';
    const secs = Math.floor(diff / 1000);
    if (secs < 60) return 'Just now';
    const mins = Math.floor(secs / 60);
    if (mins < 60) return `${mins}m ago`;
    const hrs = Math.floor(mins / 60);
    if (hrs < 24) return `${hrs}h ago`;
    const days = Math.floor(hrs / 24);
    return `${days}d ago`;
  }
}
