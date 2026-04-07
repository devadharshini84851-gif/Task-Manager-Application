import { Component, OnInit, OnDestroy, ChangeDetectorRef } from '@angular/core';
import { Router } from '@angular/router';
import { Subscription } from 'rxjs';
import { Chart, registerables } from 'chart.js';
import { TaskService } from '../../core/services/task.service';
import { LogService } from '../../core/services/log.service';
import { AuthService } from '../../core/services/auth.service';
import { UserService } from '../../core/services/user.service';
import { ThemeService } from '../../core/services/theme.service';
import { NotificationService } from '../../core/services/notification.service';
import { TaskSummary, TaskDto, LogSummary, UserStats } from '../../core/models';

Chart.register(...registerables);

@Component({
  selector: 'app-assignee-dashboard',
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.scss'],
  standalone: false
})
export class DashboardComponent implements OnInit, OnDestroy {
  taskSummary: TaskSummary | null = null;
  logSummary: LogSummary | null = null;
  userStats: UserStats | null = null;
  tasks: TaskDto[] = [];
  userName = '';
  today = new Date();

  todoTasks: TaskDto[] = [];
  inProgressTasks: TaskDto[] = [];
  doneTasks: TaskDto[] = [];
  approvedTasks: TaskDto[] = [];
  upcomingDeadlines: TaskDto[] = [];

  private subs: Subscription[] = [];
  private charts: Chart[] = [];

  constructor(
    private taskService: TaskService,
    private logService: LogService,
    private authService: AuthService,
    private userService: UserService,
    private themeService: ThemeService,
    private notificationService: NotificationService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    const user = this.authService.getUser();
    this.userName = 'Assignee';
    if (user) {
      this.userService.getUser(user.userId).subscribe(u => {
        this.userName = u.fullName;
        this.cdr.markForCheck();
      });
      this.userService.getUserStats(user.userId).subscribe({
        next: data => { this.userStats = data; this.cdr.markForCheck(); },
        error: () => { this.cdr.markForCheck(); }
      });
    }

    this.loadData();

    this.subs.push(
      this.themeService.currentTheme$.subscribe(() => {
        setTimeout(() => this.renderCharts(), 200);
      })
    );

    this.subs.push(
      this.notificationService.taskDataChanged$.subscribe(() => this.loadData())
    );
  }

  ngOnDestroy(): void {
    this.subs.forEach(s => s.unsubscribe());
    this.charts.forEach(c => c.destroy());
  }

  private loadData(): void {
    this.subs.push(
      this.taskService.getSummary().subscribe(data => {
        this.taskSummary = data;
        this.cdr.markForCheck();
        setTimeout(() => this.renderCharts(), 50);
      })
    );
    this.subs.push(
      this.logService.getSummary().subscribe(data => {
        this.logSummary = data;
        this.cdr.markForCheck();
        setTimeout(() => this.renderCharts(), 50);
      })
    );
    this.subs.push(
      this.taskService.getTasks().subscribe(data => {
        this.tasks = data;
        const sortByDeadline = (a: TaskDto, b: TaskDto) =>
          new Date(a.deadline).getTime() - new Date(b.deadline).getTime();

        this.todoTasks = data.filter(t => t.status === 'ToDo').sort(sortByDeadline).slice(0, 3);
        this.inProgressTasks = data.filter(t => t.status === 'InProgress').sort(sortByDeadline).slice(0, 3);
        this.doneTasks = data.filter(t => t.status === 'Done').sort(sortByDeadline).slice(0, 3);
        this.approvedTasks = data.filter(t => t.status === 'Approved').sort(sortByDeadline).slice(0, 3);
        this.upcomingDeadlines = data
          .filter(t => t.status !== 'Approved' && new Date(t.deadline) > new Date())
          .sort(sortByDeadline)
          .slice(0, 5);
        this.cdr.markForCheck();
      })
    );
  }

  goToManageTasks(): void {
    this.router.navigate(['/assignee/manage-tasks']);
  }

  getDaysUntil(deadline: string): number {
    const diff = new Date(deadline).getTime() - new Date().getTime();
    return Math.ceil(diff / (1000 * 60 * 60 * 24));
  }

  getDeadlineClass(deadline: string): string {
    const days = this.getDaysUntil(deadline);
    if (days <= 1) return 'urgent';
    if (days <= 3) return 'warning';
    return 'normal';
  }

  private renderCharts(): void {
    this.charts.forEach(c => c.destroy());
    this.charts = [];

    const textColor = getComputedStyle(document.documentElement).getPropertyValue('--text-primary').trim() || '#1e293b';

    if (this.taskSummary) {
      this.renderStatusDoughnut(textColor);
    }
    if (this.logSummary) {
      this.renderLogTransitionsBar(textColor);
    }
  }

  private renderStatusDoughnut(textColor: string): void {
    const canvas = document.getElementById('assigneeStatusChart') as HTMLCanvasElement;
    if (!canvas || !this.taskSummary) return;

    const chart = new Chart(canvas, {
      type: 'doughnut',
      data: {
        labels: ['To Do', 'In Progress', 'Done', 'Approved'],
        datasets: [{
          data: [
            this.taskSummary.toDoCount,
            this.taskSummary.inProgressCount,
            this.taskSummary.doneCount,
            this.taskSummary.approvedCount
          ],
          backgroundColor: ['#ED8B00', '#00A3E0', '#009A44', '#00A5A8'],
          borderWidth: 0
        }]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        cutout: '60%',
        plugins: {
          legend: {
            position: 'bottom',
            labels: { color: textColor, padding: 12, boxWidth: 14, boxHeight: 10, font: { size: 11 } }
          },
          tooltip: {
            backgroundColor: 'rgba(30,41,59,0.9)',
            titleColor: '#e2e8f0',
            bodyColor: '#e2e8f0',
            padding: 10,
            cornerRadius: 8
          }
        }
      }
    });
    this.charts.push(chart);
  }

  private renderLogTransitionsBar(textColor: string): void {
    const canvas = document.getElementById('assigneeLogChart') as HTMLCanvasElement;
    if (!canvas || !this.logSummary) return;

    const chart = new Chart(canvas, {
      type: 'bar',
      data: {
        labels: ['Log Transitions'],
        datasets: [
          { label: 'Created → ToDo', data: [this.logSummary.createdToToDoCount], backgroundColor: '#ED8B00', borderRadius: 4 },
          { label: 'ToDo → InProgress', data: [this.logSummary.toDoToInProgressCount], backgroundColor: '#00A3E0', borderRadius: 4 },
          { label: 'InProgress → Done', data: [this.logSummary.inProgressToDoneCount], backgroundColor: '#009A44', borderRadius: 4 },
          { label: 'Done → Approved', data: [this.logSummary.doneToApprovedCount], backgroundColor: '#00A5A8', borderRadius: 4 }
        ]
      },
      options: {
        indexAxis: 'y',
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          legend: {
            position: 'bottom',
            labels: { color: textColor, padding: 10, boxWidth: 14, boxHeight: 10, font: { size: 11 } }
          },
          tooltip: {
            backgroundColor: 'rgba(30,41,59,0.9)',
            titleColor: '#e2e8f0',
            bodyColor: '#e2e8f0',
            padding: 10,
            cornerRadius: 8
          }
        },
        scales: {
          x: {
            stacked: true,
            ticks: { color: textColor, stepSize: 1 },
            grid: { color: 'rgba(148,163,184,0.1)' }
          },
          y: {
            stacked: true,
            ticks: { display: false },
            grid: { display: false }
          }
        }
      }
    });
    this.charts.push(chart);
  }
}
