import { Component, OnInit, OnDestroy, ChangeDetectorRef } from '@angular/core';
import { Subscription } from 'rxjs';
import { TaskService } from '../../core/services/task.service';
import { NotificationService } from '../../core/services/notification.service';
import { TaskDto, LogResponse, UpdateTask } from '../../core/models';

@Component({
  selector: 'app-manage-tasks',
  templateUrl: './manage-tasks.component.html',
  styleUrls: ['./manage-tasks.component.scss'],
  standalone: false
})
export class ManageTasksComponent implements OnInit, OnDestroy {
  tasks: TaskDto[] = [];
  searchTerm = '';
  filterPriority = '';
  filterStatus = '';
  filterFromDate = '';
  filterToDate = '';

  currentPage = 1;
  totalPages = 1;
  totalCount = 0;

  sortColumn = 'deadline';
  sortDirection: 'asc' | 'desc' = 'asc';

  expandedTaskId: number | null = null;
  expandedLogs: LogResponse[] = [];
  logsLoading = false;

  viewTask: TaskDto | null = null;

  editTask: TaskDto | null = null;
  editForm: UpdateTask = {};
  editLoading = false;
  editError = '';
  editSuccess = '';

  deleteConfirmTask: TaskDto | null = null;
  deleteError = '';

  freezeTask: TaskDto | null = null;
  freezeComment = '';
  freezeLoading = false;
  freezeError = '';

  private subs: Subscription[] = [];

  constructor(
    private taskService: TaskService,
    private notificationService: NotificationService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadTasks();
    this.subs.push(
      this.notificationService.taskDataChanged$.subscribe(() => this.loadTasks())
    );
  }

  ngOnDestroy(): void {
    this.subs.forEach(s => s.unsubscribe());
  }

  loadTasks(): void {
    const filters: any = { page: this.currentPage, pageSize: 10 };
    if (this.filterPriority) filters.priority = this.filterPriority;
    if (this.filterStatus) filters.status = this.filterStatus;
    if (this.searchTerm) filters.search = this.searchTerm;
    if (this.sortColumn) filters.sortColumn = this.sortColumn;
    if (this.sortDirection) filters.sortDirection = this.sortDirection;
    if (this.filterFromDate) filters.fromDate = this.filterFromDate;
    if (this.filterToDate) filters.toDate = this.filterToDate;

    this.taskService.filterTasks(filters).subscribe(data => {
      this.tasks = data.items;
      this.totalPages = data.totalPages;
      this.totalCount = data.totalCount;
      this.cdr.markForCheck();
    });
  }

  onSearch(): void {
    this.currentPage = 1;
    this.loadTasks();
  }

  goToPage(page: number): void {
    if (page < 1 || page > this.totalPages) return;
    this.currentPage = page;
    this.loadTasks();
  }

  toggleExpand(task: TaskDto): void {
    if (this.expandedTaskId === task.id) {
      this.expandedTaskId = null;
      return;
    }
    this.expandedTaskId = task.id;
    this.logsLoading = true;
    this.taskService.getTaskLogs(task.id).subscribe({
      next: (logs) => {
        this.expandedLogs = logs;
        this.logsLoading = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.expandedLogs = [];
        this.logsLoading = false;
        this.cdr.markForCheck();
      }
    });
  }

  sort(column: string): void {
    if (this.sortColumn === column) {
      this.sortDirection = this.sortDirection === 'asc' ? 'desc' : 'asc';
    } else {
      this.sortColumn = column;
      this.sortDirection = 'asc';
    }
    this.currentPage = 1;
    this.loadTasks();
  }

  getSortIcon(column: string): string {
    if (this.sortColumn !== column) return '';
    return this.sortDirection === 'asc' ? ' ▲' : ' ▼';
  }

  getPriorityClass(priority: string): string {
    return 'badge-' + priority.toLowerCase();
  }

  getStatusClass(status: string): string {
    switch (status) {
      case 'ToDo': return 'badge-todo';
      case 'InProgress': return 'badge-progress';
      case 'Done': return 'badge-done';
      case 'Approved': return 'badge-approved';
      case 'Overdue': return 'badge-overdue';
      default: return '';
    }
  }

  openView(task: TaskDto, event: Event): void {
    event.stopPropagation();
    this.viewTask = task;
  }

  closeView(): void {
    this.viewTask = null;
  }

  openEdit(task: TaskDto, event: Event): void {
    event.stopPropagation();
    this.editTask = task;
    this.editForm = {
      title: task.title,
      description: task.description,
      priority: task.priority,
      deadline: task.deadline ? task.deadline.substring(0, 16) : '',
      status: task.status,
      comment: ''
    };
    this.editError = '';
    this.editSuccess = '';
  }

  closeEdit(): void {
    this.editTask = null;
  }

  submitEdit(): void {
    if (!this.editTask) return;
    this.editLoading = true;
    this.editError = '';
    this.editSuccess = '';

    this.taskService.updateTask(this.editTask.id, this.editForm).subscribe({
      next: () => {
        this.editLoading = false;
        this.editSuccess = 'Task updated successfully';
        this.loadTasks();
        this.cdr.markForCheck();
        setTimeout(() => this.closeEdit(), 1200);
      },
      error: (err) => {
        this.editLoading = false;
        this.editError = err.error?.message || 'Failed to update task';
        this.cdr.markForCheck();
      }
    });
  }

  promptDelete(task: TaskDto, event: Event): void {
    event.stopPropagation();
    this.deleteConfirmTask = task;
    this.deleteError = '';
  }

  cancelDelete(): void {
    this.deleteConfirmTask = null;
    this.deleteError = '';
  }

  confirmDelete(): void {
    if (!this.deleteConfirmTask) return;
    const taskId = this.deleteConfirmTask.id;

    this.taskService.deleteTask(taskId).subscribe({
      next: () => {
        this.tasks = this.tasks.filter(t => t.id !== taskId);
        if (this.expandedTaskId === taskId) this.expandedTaskId = null;
        this.deleteConfirmTask = null;
        this.deleteError = '';
        this.cdr.markForCheck();
      },
      error: (err) => {
        this.deleteError = err.error?.message || 'Failed to delete task';
        this.cdr.markForCheck();
      }
    });
  }

  openFreeze(task: TaskDto, event: Event): void {
    event.stopPropagation();
    this.freezeTask = task;
    this.freezeComment = '';
    this.freezeError = '';
  }

  closeFreeze(): void {
    this.freezeTask = null;
    this.freezeComment = '';
    this.freezeError = '';
  }

  confirmFreeze(): void {
    if (!this.freezeTask || !this.freezeComment.trim()) {
      this.freezeError = 'Comment is required';
      return;
    }
    this.freezeLoading = true;
    this.freezeError = '';

    this.taskService.updateTask(this.freezeTask.id, {
      isFreezeToggle: true,
      comment: this.freezeComment.trim()
    }).subscribe({
      next: () => {
        this.freezeLoading = false;
        this.closeFreeze();
        this.loadTasks();
        this.cdr.markForCheck();
      },
      error: (err) => {
        this.freezeLoading = false;
        this.freezeError = err.error?.message || 'Failed to toggle freeze';
        this.cdr.markForCheck();
      }
    });
  }
}
