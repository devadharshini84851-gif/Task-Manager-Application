import { Component, OnInit, OnDestroy, ChangeDetectorRef } from '@angular/core';
import { Subscription } from 'rxjs';
import { UserService } from '../../core/services/user.service';
import { TaskService } from '../../core/services/task.service';
import { NotificationService } from '../../core/services/notification.service';
import { UserResponse, TaskDto } from '../../core/models';

@Component({
  selector: 'app-manage-users',
  templateUrl: './manage-users.component.html',
  styleUrls: ['./manage-users.component.scss'],
  standalone: false
})
export class ManageUsersComponent implements OnInit, OnDestroy {
  users: UserResponse[] = [];
  allUsers: UserResponse[] = [];
  allTasks: TaskDto[] = [];
  searchTerm = '';
  filterRole = '';
  filterActive = '';
  filterFirstLogin = '';
  expandedUserId: number | null = null;
  expandedData: { label: string; items: string[] } = { label: '', items: [] };

  currentPage = 1;
  totalPages = 1;
  totalCount = 0;

  sortColumn: string = 'id';
  sortDirection: 'asc' | 'desc' = 'asc';

  deleteConfirmUser: UserResponse | null = null;
  deleteError = '';

  private subs: Subscription[] = [];

  constructor(
    private userService: UserService,
    private taskService: TaskService,
    private notificationService: NotificationService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadUsers();
    this.userService.getUsers().subscribe(data => { this.allUsers = data; this.cdr.markForCheck(); });
    this.taskService.getTasks().subscribe(data => { this.allTasks = data; this.cdr.markForCheck(); });
    this.subs.push(
      this.notificationService.userDataChanged$.subscribe(() => {
        this.loadUsers();
        this.userService.getUsers().subscribe(data => { this.allUsers = data; this.cdr.markForCheck(); });
      })
    );
  }

  ngOnDestroy(): void {
    this.subs.forEach(s => s.unsubscribe());
  }

  loadUsers(): void {
    const filters: any = {};
    if (this.filterRole) filters.role = this.filterRole;
    if (this.filterActive !== '') filters.isActive = this.filterActive === 'true';
    if (this.filterFirstLogin !== '') filters.isFirstTimeLogin = this.filterFirstLogin === 'true';
    if (this.searchTerm) filters.search = this.searchTerm;

    filters.page = this.currentPage;
    filters.pageSize = 10;
    if (this.sortColumn) filters.sortColumn = this.sortColumn;
    if (this.sortDirection) filters.sortDirection = this.sortDirection;

    this.userService.filterUsers(filters).subscribe(data => {
      this.users = data.items;
      this.totalPages = data.totalPages;
      this.totalCount = data.totalCount;
      this.cdr.markForCheck();
    });
  }

  onSearch(): void {
    this.currentPage = 1;
    this.loadUsers();
  }

  goToPage(page: number): void {
    if (page < 1 || page > this.totalPages) return;
    this.currentPage = page;
    this.loadUsers();
  }

  toggleActive(user: UserResponse, event: Event): void {
    event.stopPropagation();
    this.userService.updateUser(user.id, { isActive: !user.isActive }).subscribe({
      next: () => {
        user.isActive = !user.isActive;
        this.cdr.markForCheck();
      }
    });
  }

  toggleExpand(user: UserResponse): void {
    if (this.expandedUserId === user.id) {
      this.expandedUserId = null;
      return;
    }

    this.expandedUserId = user.id;

    if (user.role === 'Assignee') {
      const tasks = this.allTasks.filter(t => t.assigneeId === user.id);
      this.expandedData = {
        label: 'Assigned Tasks',
        items: tasks.length ? tasks.map(t => t.title) : ['No tasks assigned']
      };
    } else if (user.role === 'Creator') {
      const createdTasks = this.allTasks.filter(t => t.creatorId === user.id);
      const assigneeIds = [...new Set(createdTasks.map(t => t.assigneeId))];
      const lines: string[] = [];
      assigneeIds.forEach(aid => {
        const assignee = this.allUsers.find(u => u.id === aid);
        const assigneeName = assignee ? assignee.fullName : `User #${aid}`;
        createdTasks.filter(t => t.assigneeId === aid).forEach(t => {
          lines.push(`${assigneeName} → ${t.title}`);
        });
      });
      this.expandedData = {
        label: 'Assignees & Tasks',
        items: lines.length ? lines : ['No tasks created']
      };
    } else if (user.role === 'Admin') {
      const creators = this.allUsers.filter(u => u.role === 'Creator');
      this.expandedData = {
        label: 'Creators',
        items: creators.length ? creators.map(c => c.fullName) : ['No creators found']
      };
    }

    this.cdr.markForCheck();
  }

  sort(column: string): void {
    if (this.sortColumn === column) {
      this.sortDirection = this.sortDirection === 'asc' ? 'desc' : 'asc';
    } else {
      this.sortColumn = column;
      this.sortDirection = 'asc';
    }
    this.currentPage = 1;
    this.loadUsers();
  }

  getSortIcon(column: string): string {
    if (this.sortColumn !== column) return '';
    return this.sortDirection === 'asc' ? ' ▲' : ' ▼';
  }

  promptDelete(user: UserResponse, event: Event): void {
    event.stopPropagation();
    this.deleteConfirmUser = user;
    this.deleteError = '';
  }

  cancelDelete(): void {
    this.deleteConfirmUser = null;
    this.deleteError = '';
  }

  confirmDelete(): void {
    if (!this.deleteConfirmUser) return;
    const userId = this.deleteConfirmUser.id;

    this.userService.deleteUser(userId).subscribe({
      next: () => {
        this.users = this.users.filter(u => u.id !== userId);
        this.allUsers = this.allUsers.filter(u => u.id !== userId);
        if (this.expandedUserId === userId) this.expandedUserId = null;
        this.deleteConfirmUser = null;
        this.deleteError = '';
        this.cdr.markForCheck();
      },
      error: (err) => {
        this.deleteError = err.error?.message || 'Failed to delete user';
        this.cdr.markForCheck();
      }
    });
  }

  getAvatarColor(role: string): string {
    switch (role) {
      case 'Admin': return '#DA291C';
      case 'Creator': return '#62B5E5';
      case 'Assignee': return '#ED8B00';
      default: return '#0076A8';
    }
  }
}
