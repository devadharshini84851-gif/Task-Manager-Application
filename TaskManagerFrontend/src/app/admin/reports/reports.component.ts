import { Component, OnInit, OnDestroy, ChangeDetectorRef } from '@angular/core';
import { Subscription } from 'rxjs';
import { TaskService } from '../../core/services/task.service';
import { LogService } from '../../core/services/log.service';
import { ReportService, ReportResponse } from '../../core/services/report.service';
import { NotificationService } from '../../core/services/notification.service';
import { TaskSummary, LogSummary } from '../../core/models';

@Component({
  selector: 'app-admin-reports',
  templateUrl: './reports.component.html',
  styleUrls: ['./reports.component.scss'],
  standalone: false
})
export class ReportsComponent implements OnInit, OnDestroy {
  taskSummary: TaskSummary | null = null;
  logSummary: LogSummary | null = null;
  downloading = false;
  downloadProgress = 0;
  downloadError = '';
  showColumnModal = false;

  reports: ReportResponse[] = [];
  reportPage = 1;
  reportTotalPages = 1;
  reportTotalCount = 0;

  userColumns = [
    { name: 'ID', checked: true },
    { name: 'Full Name', checked: true },
    { name: 'Email', checked: true },
    { name: 'Role', checked: true },
    { name: 'Is Active', checked: true },
    { name: 'First Time Login', checked: true },
    { name: 'Created At', checked: true }
  ];

  taskColumns = [
    { name: 'ID', checked: true },
    { name: 'Title', checked: true },
    { name: 'Description', checked: true },
    { name: 'Category', checked: true },
    { name: 'Priority', checked: true },
    { name: 'Status', checked: true },
    { name: 'Deadline', checked: true },
    { name: 'Creator', checked: true },
    { name: 'Assignee', checked: true },
    { name: 'Created At', checked: true },
    { name: 'Updated At', checked: true },
    { name: 'Total Hours', checked: true }
  ];

  logColumns = [
    { name: 'ID', checked: true },
    { name: 'Task ID', checked: true },
    { name: 'Action Type', checked: true },
    { name: 'Previous Status', checked: true },
    { name: 'Current Status', checked: true },
    { name: 'Comment', checked: true },
    { name: 'Updated By User ID', checked: true },
    { name: 'Updated At', checked: true },
    { name: 'Time Taken (Hours)', checked: true }
  ];

  constructor(
    private taskService: TaskService,
    private logService: LogService,
    private reportService: ReportService,
    private notificationService: NotificationService,
    private cdr: ChangeDetectorRef
  ) {}

  private subs: Subscription[] = [];

  ngOnInit(): void {
    this.loadStats();
    this.loadReports();
    this.subs.push(
      this.notificationService.taskDataChanged$.subscribe(() => this.loadStats()),
      this.notificationService.reportDataChanged$.subscribe(() => this.loadReports())
    );
  }

  ngOnDestroy(): void {
    this.subs.forEach(s => s.unsubscribe());
  }

  private loadStats(): void {
    this.taskService.getSummary().subscribe(data => {
      this.taskSummary = data;
      this.cdr.markForCheck();
    });
    this.logService.getSummary().subscribe(data => {
      this.logSummary = data;
      this.cdr.markForCheck();
    });
  }

  loadReports(): void {
    this.reportService.getReports(this.reportPage, 10).subscribe(data => {
      this.reports = data.items;
      this.reportTotalPages = data.totalPages;
      this.reportTotalCount = data.totalCount;
      this.cdr.markForCheck();
    });
  }

  goToReportPage(page: number): void {
    if (page < 1 || page > this.reportTotalPages) return;
    this.reportPage = page;
    this.loadReports();
  }

  openColumnModal(): void {
    this.showColumnModal = true;
  }

  closeColumnModal(): void {
    this.showColumnModal = false;
  }

  toggleAllUser(event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.userColumns.forEach(c => c.checked = checked);
  }

  toggleAllTask(event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.taskColumns.forEach(c => c.checked = checked);
  }

  toggleAllLog(event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.logColumns.forEach(c => c.checked = checked);
  }

  get allUserChecked(): boolean { return this.userColumns.every(c => c.checked); }
  get allTaskChecked(): boolean { return this.taskColumns.every(c => c.checked); }
  get allLogChecked(): boolean { return this.logColumns.every(c => c.checked); }

  get hasAnySelected(): boolean {
    return this.userColumns.some(c => c.checked) || this.taskColumns.some(c => c.checked) || this.logColumns.some(c => c.checked);
  }

  downloadReport(): void {
    this.downloading = true;
    this.downloadProgress = 0;
    this.downloadError = '';
    this.showColumnModal = false;
    this.cdr.markForCheck();

    const progressInterval = setInterval(() => {
      if (this.downloadProgress < 90) {
        this.downloadProgress += Math.random() * 15 + 5;
        if (this.downloadProgress > 90) this.downloadProgress = 90;
        this.cdr.markForCheck();
      }
    }, 300);

    const userCols = this.userColumns.filter(c => c.checked).map(c => c.name);
    const taskCols = this.taskColumns.filter(c => c.checked).map(c => c.name);
    const logCols = this.logColumns.filter(c => c.checked).map(c => c.name);
    this.reportService.downloadReport(userCols, taskCols, logCols).subscribe({
      next: (blob) => {
        clearInterval(progressInterval);
        this.downloadProgress = 100;
        this.cdr.markForCheck();
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `TaskManager_Report_Admin_${new Date().toISOString().slice(0, 10)}.xlsx`;
        a.click();
        window.URL.revokeObjectURL(url);
        this.loadReports();
        setTimeout(() => {
          this.downloading = false;
          this.downloadProgress = 0;
          this.cdr.markForCheck();
        }, 800);
      },
      error: (err) => {
        clearInterval(progressInterval);
        if (err.error instanceof Blob) {
          err.error.text().then((text: string) => {
            try {
              const parsed = JSON.parse(text);
              this.downloadError = parsed.message || 'Failed to download report';
            } catch {
              this.downloadError = text || 'Failed to download report';
            }
            this.cdr.markForCheck();
          });
        } else {
          this.downloadError = err.error?.message || 'Failed to download report';
        }
        this.downloading = false;
        this.downloadProgress = 0;
        this.cdr.markForCheck();
      }
    });
  }
}
