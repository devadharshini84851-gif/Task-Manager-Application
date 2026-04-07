import { Component, OnInit, OnDestroy, ChangeDetectorRef } from '@angular/core';
import { Subscription } from 'rxjs';
import { Router } from '@angular/router';
import { TaskService } from '../../core/services/task.service';
import { VoiceCommandService } from '../../core/services/voice-command.service';
import { CreateTask } from '../../core/models';

@Component({
  selector: 'app-add-task-form',
  templateUrl: './add-task-form.component.html',
  styleUrls: ['./add-task-form.component.scss'],
  standalone: false
})
export class AddTaskFormComponent implements OnInit, OnDestroy {
  private voiceSub!: Subscription;
  task: CreateTask = {
    title: '',
    description: '',
    categoryTag: '',
    priority: '',
    deadline: '',
    assigneeId: 0,
    assigneeIds: [],
    comment: ''
  };

  assignees: { id: number; fullName: string }[] = [];
  selectedAssigneeIds: number[] = [];
  assigneeSearch = '';
  loading = false;
  successMessage = '';
  errorMessage = '';

  constructor(
    private taskService: TaskService,
    private voiceCommandService: VoiceCommandService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.taskService.getAssignees().subscribe({
      next: (data) => {
        this.assignees = data;
        this.cdr.markForCheck();
      },
      error: () => {
        this.errorMessage = 'Failed to load assignees';
        this.cdr.markForCheck();
      }
    });

    this.applyVoiceData(this.voiceCommandService.consumeTaskFormData());

    this.voiceSub = this.voiceCommandService.taskFormData$.subscribe(data => {
      this.applyVoiceData(data);
    });
  }

  ngOnDestroy(): void {
    this.voiceSub?.unsubscribe();
  }

  private applyVoiceData(data: Record<string, string> | null): void {
    if (!data) return;
    if (data['title']) this.task.title = data['title'];
    if (data['description']) this.task.description = data['description'];
    if (data['categoryTag']) this.task.categoryTag = data['categoryTag'];
    if (data['deadline']) this.task.deadline = data['deadline'];
    if (data['priority']) this.task.priority = data['priority'];
    if (data['comment']) this.task.comment = data['comment'];
    this.cdr.markForCheck();
  }

  onSubmit(): void {
    this.successMessage = '';
    this.errorMessage = '';
    this.loading = true;

    this.task.assigneeIds = [...this.selectedAssigneeIds];
    this.task.assigneeId = this.selectedAssigneeIds[0] || 0;

    this.taskService.createTask(this.task).subscribe({
      next: (result) => {
        this.loading = false;
        this.successMessage = `Task created successfully! (ID: ${result.taskId})`;
        this.resetForm();
        this.cdr.markForCheck();
        setTimeout(() => this.router.navigate(['/creator/manage-tasks']), 1200);
      },
      error: (err) => {
        this.loading = false;
        if (err.error?.message) {
          this.errorMessage = err.error.message;
        } else if (err.error?.errors) {
          const firstKey = Object.keys(err.error.errors)[0];
          this.errorMessage = err.error.errors[firstKey]?.[0] || 'Validation failed';
        } else if (typeof err.error === 'string') {
          this.errorMessage = err.error;
        } else {
          this.errorMessage = 'Failed to create task';
        }
        this.cdr.markForCheck();
      }
    });
  }

  resetForm(): void {
    this.task = {
      title: '',
      description: '',
      categoryTag: '',
      priority: '',
      deadline: '',
      assigneeId: 0,
      assigneeIds: [],
      comment: ''
    };
    this.selectedAssigneeIds = [];
    this.assigneeSearch = '';
  }

  get filteredAssignees(): { id: number; fullName: string }[] {
    if (!this.assigneeSearch.trim()) return this.assignees;
    const q = this.assigneeSearch.toLowerCase();
    return this.assignees.filter(a => a.fullName.toLowerCase().includes(q));
  }

  toggleAssignee(id: number): void {
    const idx = this.selectedAssigneeIds.indexOf(id);
    if (idx === -1) {
      this.selectedAssigneeIds.push(id);
    } else {
      this.selectedAssigneeIds.splice(idx, 1);
    }
  }

  isAssigneeSelected(id: number): boolean {
    return this.selectedAssigneeIds.includes(id);
  }

  getAssigneeName(id: number): string {
    return this.assignees.find(a => a.id === id)?.fullName || '';
  }

  goBack(): void {
    this.router.navigate(['/creator/add-task']);
  }
}
