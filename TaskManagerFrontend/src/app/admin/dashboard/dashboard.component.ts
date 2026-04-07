import { Component, OnInit, OnDestroy, ChangeDetectorRef } from '@angular/core';
import { Subscription } from 'rxjs';
import { Chart, registerables } from 'chart.js';
import { TaskService } from '../../core/services/task.service';
import { UserService } from '../../core/services/user.service';
import { LogService } from '../../core/services/log.service';
import { AuthService } from '../../core/services/auth.service';
import { ThemeService } from '../../core/services/theme.service';
import { NotificationService } from '../../core/services/notification.service';
import { TaskSummary, UserSummary, LogSummary, UserResponse } from '../../core/models';

Chart.register(...registerables);

@Component({
  selector: 'app-dashboard',
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.scss'],
  standalone: false
})
export class DashboardComponent implements OnInit, OnDestroy {
  taskSummary: TaskSummary | null = null;
  userSummary: UserSummary | null = null;
  logSummary: LogSummary | null = null;
  users: UserResponse[] = [];
  userName = '';
  today = new Date();

  private subs: Subscription[] = [];
  private charts: Chart[] = [];

  constructor(
    private taskService: TaskService,
    private userService: UserService,
    private logService: LogService,
    private authService: AuthService,
    private themeService: ThemeService,
    private notificationService: NotificationService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    const user = this.authService.getUser();
    this.userName = 'Admin';
    if (user) {
      this.userService.getUser(user.userId).subscribe(u => {
        this.userName = u.fullName;
        this.cdr.markForCheck();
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
    this.subs.push(
      this.notificationService.userDataChanged$.subscribe(() => this.loadData())
    );
  }

  ngOnDestroy(): void {
    this.subs.forEach(s => s.unsubscribe());
    this.charts.forEach(c => c.destroy());
  }

  private loadData(): void {
    this.subs.push(
      this.taskService.getSummary().subscribe(data => { this.taskSummary = data; this.cdr.markForCheck(); })
    );
    this.subs.push(
      this.userService.getSummary().subscribe(data => {
        this.userSummary = data;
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
      this.userService.getUsers().subscribe(data => {
        this.users = data;
        this.cdr.markForCheck();
        setTimeout(() => this.renderCharts(), 50);
      })
    );
  }

  private renderCharts(): void {
    if (!this.userSummary) return;

    this.charts.forEach(c => c.destroy());
    this.charts = [];

    const textColor = getComputedStyle(document.documentElement).getPropertyValue('--text-primary').trim() || '#1e293b';

    this.renderUserCountsArea(textColor);

    if (this.logSummary) {
      this.renderLogTransitionsBar(textColor);
    }

    this.createChart('rolesPieChart', 'doughnut', {
      labels: ['Admin', 'Creator', 'Assignee'],
      datasets: [{
        data: [this.userSummary.adminCount, this.userSummary.creatorCount, this.userSummary.assigneeCount],
        backgroundColor: ['#DA291C', '#62B5E5', '#ED8B00'],
        borderWidth: 0
      }]
    }, textColor);

    this.createChart('activeStatusChart', 'doughnut', {
      labels: ['Active', 'Inactive'],
      datasets: [{
        data: [this.userSummary.activeCount, this.userSummary.inactiveCount],
        backgroundColor: ['#009A44', '#97999B'],
        borderWidth: 0
      }]
    }, textColor);

    this.createChart('firstTimeLoginChart', 'doughnut', {
      labels: ['First Login (Yes)', 'First Login (No)'],
      datasets: [{
        data: [this.userSummary.firstTimeLoginTrueCount, this.userSummary.firstTimeLoginFalseCount],
        backgroundColor: ['#ED8B00', '#0076A8'],
        borderWidth: 0
      }]
    }, textColor);
  }

  private renderUserCountsArea(textColor: string): void {
    const canvas = document.getElementById('userCountsAreaChart') as HTMLCanvasElement;
    if (!canvas || !this.userSummary) return;

    const labels = ['Admin', 'Creator', 'Assignee'];
    const values = [this.userSummary.adminCount, this.userSummary.creatorCount, this.userSummary.assigneeCount];

    const chart = new Chart(canvas, {
      type: 'line',
      data: {
        labels,
        datasets: [{
          label: 'User Count',
          data: values,
          fill: true,
          backgroundColor: 'rgba(99, 102, 241, 0.15)',
          borderColor: '#0076A8',
          borderWidth: 2.5,
          pointBackgroundColor: ['#DA291C', '#62B5E5', '#ED8B00'],
          pointBorderColor: '#fff',
          pointBorderWidth: 2,
          pointRadius: 7,
          pointHoverRadius: 10,
          tension: 0.4
        }]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          legend: { display: false },
          tooltip: {
            backgroundColor: 'rgba(30,41,59,0.9)',
            titleColor: '#e2e8f0',
            bodyColor: '#e2e8f0',
            padding: 10,
            cornerRadius: 8,
            displayColors: false
          }
        },
        scales: {
          x: {
            ticks: { color: textColor, font: { weight: 'bold' as const } },
            grid: { display: false }
          },
          y: {
            beginAtZero: true,
            ticks: { color: textColor, stepSize: 1 },
            grid: { color: 'rgba(148,163,184,0.1)' }
          }
        }
      }
    });
    this.charts.push(chart);
  }

  private renderLogTransitionsBar(textColor: string): void {
    const canvas = document.getElementById('logTransitionsBarChart') as HTMLCanvasElement;
    if (!canvas || !this.logSummary) return;

    const chart = new Chart(canvas, {
      type: 'bar',
      data: {
        labels: ['Log Transitions'],
        datasets: [
          {
            label: 'Created → ToDo',
            data: [this.logSummary.createdToToDoCount],
            backgroundColor: '#ED8B00',
            borderRadius: 4
          },
          {
            label: 'ToDo → InProgress',
            data: [this.logSummary.toDoToInProgressCount],
            backgroundColor: '#00A3E0',
            borderRadius: 4
          },
          {
            label: 'InProgress → Done',
            data: [this.logSummary.inProgressToDoneCount],
            backgroundColor: '#009A44',
            borderRadius: 4
          },
          {
            label: 'Done → Approved',
            data: [this.logSummary.doneToApprovedCount],
            backgroundColor: '#00A5A8',
            borderRadius: 4
          }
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
      },
      plugins: [{
        id: 'barValueLabels',
        afterDatasetsDraw(chart: Chart) {
          const ctx = chart.ctx;
          chart.data.datasets.forEach((dataset, i) => {
            const meta = chart.getDatasetMeta(i);
            meta.data.forEach((bar, index) => {
              const value = dataset.data[index] as number;
              if (value > 0) {
                ctx.save();
                ctx.fillStyle = '#fff';
                ctx.font = 'bold 12px Inter, sans-serif';
                ctx.textAlign = 'center';
                ctx.textBaseline = 'middle';
                const barEl = bar as any;
                const x = (barEl.x + barEl.base) / 2;
                const y = barEl.y;
                ctx.fillText(String(value), x, y);
                ctx.restore();
              }
            });
          });
        }
      }]
    });
    this.charts.push(chart);
  }

  private createChart(canvasId: string, type: 'doughnut', data: any, textColor: string): void {
    const canvas = document.getElementById(canvasId) as HTMLCanvasElement;
    if (!canvas) return;

    const chart = new Chart(canvas, {
      type,
      data,
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          legend: {
            position: 'bottom',
            labels: { color: textColor, padding: 12, boxWidth: 14, boxHeight: 10 }
          }
        },
        cutout: '60%'
      }
    });
    this.charts.push(chart);
  }

  private createBarChart(canvasId: string, data: any, textColor: string, suggestedMax?: number): void {
    const canvas = document.getElementById(canvasId) as HTMLCanvasElement;
    if (!canvas) return;

    const chart = new Chart(canvas, {
      type: 'bar',
      data,
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          legend: {
            labels: { color: textColor }
          }
        },
        scales: {
          x: { ticks: { color: textColor }, grid: { display: false } },
          y: {
            ticks: { color: textColor, stepSize: 1 },
            grid: { color: 'rgba(148,163,184,0.1)' },
            beginAtZero: true,
            suggestedMax: suggestedMax
          }
        }
      }
    });
    this.charts.push(chart);
  }
}
