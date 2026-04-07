import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { Router } from '@angular/router';
import { TaskService } from '../../core/services/task.service';

@Component({
  selector: 'app-add-task-csv',
  templateUrl: './add-task-csv.component.html',
  styleUrls: ['./add-task-csv.component.scss'],
  standalone: false
})
export class AddTaskCsvComponent implements OnInit {
  assignees: { id: number; fullName: string }[] = [];
  parsedTasks: any[] = [];
  errors: string[] = [];
  successCount = 0;
  failCount = 0;
  loading = false;
  submitted = false;
  fileName = '';

  constructor(
    private taskService: TaskService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.taskService.getAssignees().subscribe(data => {
      this.assignees = data;
      this.cdr.markForCheck();
    });
  }

  goBack(): void {
    this.router.navigate(['/creator/add-task']);
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (!input.files || input.files.length === 0) return;

    const file = input.files[0];
    this.fileName = file.name;
    this.errors = [];
    this.parsedTasks = [];
    this.submitted = false;
    this.successCount = 0;
    this.failCount = 0;

    const reader = new FileReader();
    reader.onload = () => {
      const text = reader.result as string;
      this.parseCSV(text);
      this.cdr.markForCheck();
    };
    reader.readAsText(file);
  }

  private parseCSV(text: string): void {
    const lines = text.split('\n').map(l => l.trim()).filter(l => l.length > 0);
    if (lines.length < 2) {
      this.errors.push('CSV must have a header row and at least one data row');
      return;
    }

    const header = lines[0].toLowerCase().split(',').map(h => h.trim());
    const required = ['title', 'description', 'categorytag', 'priority', 'deadline', 'assigneeid'];
    const missing = required.filter(r => !header.includes(r));
    if (missing.length > 0) {
      this.errors.push(`Missing columns: ${missing.join(', ')}`);
      return;
    }

    const validPriorities = ['low', 'medium', 'high'];
    const assigneeIds = new Set(this.assignees.map(a => a.id));

    for (let i = 1; i < lines.length; i++) {
      const values = this.splitCSVLine(lines[i]);
      if (values.length !== header.length) {
        this.errors.push(`Row ${i}: column count mismatch (expected ${header.length}, got ${values.length})`);
        continue;
      }

      const row: any = {};
      header.forEach((h, idx) => row[h] = values[idx]);

      if (!row.title) { this.errors.push(`Row ${i}: title is required`); continue; }
      if (!row.description) { this.errors.push(`Row ${i}: description is required`); continue; }
      if (!row.categorytag) { this.errors.push(`Row ${i}: categoryTag is required`); continue; }
      if (!validPriorities.includes(row.priority?.toLowerCase())) {
        this.errors.push(`Row ${i}: priority must be Low, Medium, or High`);
        continue;
      }

      const deadlineRaw = row.deadline?.trim();
      const dateFormatRegex = /^\d{4}-\d{2}-\d{2}$/;
      if (!dateFormatRegex.test(deadlineRaw)) {
        this.errors.push(`Row ${i}: deadline must be in YYYY-MM-DD format (got "${deadlineRaw}")`);
        continue;
      }
      const deadlineDate = new Date(deadlineRaw + 'T00:00:00');
      if (isNaN(deadlineDate.getTime())) {
        this.errors.push(`Row ${i}: invalid deadline date`);
        continue;
      }
      if (deadlineDate < new Date()) {
        this.errors.push(`Row ${i}: deadline cannot be in the past`);
        continue;
      }

      const rawIds = (row.assigneeid || '').split(/[;|]/).map((s: string) => s.trim()).filter((s: string) => s.length > 0);
      const parsedIds: number[] = [];
      let assigneeValid = true;
      for (const rawId of rawIds) {
        const aid = parseInt(rawId, 10);
        if (isNaN(aid) || !assigneeIds.has(aid)) {
          this.errors.push(`Row ${i}: invalid assigneeId (${rawId})`);
          assigneeValid = false;
          break;
        }
        parsedIds.push(aid);
      }
      if (!assigneeValid || parsedIds.length === 0) {
        if (assigneeValid) this.errors.push(`Row ${i}: assigneeId is required`);
        continue;
      }

      const priority = row.priority.charAt(0).toUpperCase() + row.priority.slice(1).toLowerCase();

      this.parsedTasks.push({
        title: row.title,
        description: row.description,
        categoryTag: row.categorytag,
        priority,
        deadline: deadlineRaw,
        assigneeId: parsedIds[0],
        assigneeIds: parsedIds,
        comment: row.comment || ''
      });
    }
  }

  private splitCSVLine(line: string): string[] {
    const result: string[] = [];
    let current = '';
    let inQuotes = false;
    for (const char of line) {
      if (char === '"') { inQuotes = !inQuotes; }
      else if (char === ',' && !inQuotes) { result.push(current.trim()); current = ''; }
      else { current += char; }
    }
    result.push(current.trim());
    return result;
  }

  submitTasks(): void {
    if (this.parsedTasks.length === 0) return;
    this.loading = true;
    this.successCount = 0;
    this.failCount = 0;
    this.submitted = false;

    let completed = 0;
    const total = this.parsedTasks.length;

    this.parsedTasks.forEach(task => {
      this.taskService.createTask(task).subscribe({
        next: () => { this.successCount++; checkDone(); },
        error: () => { this.failCount++; checkDone(); }
      });
    });

    const checkDone = () => {
      completed++;
      if (completed === total) {
        this.loading = false;
        this.submitted = true;
        this.parsedTasks = [];
        this.cdr.markForCheck();
        setTimeout(() => this.router.navigate(['/creator/dashboard']), 1500);
      }
    };
  }

  reset(): void {
    this.parsedTasks = [];
    this.errors = [];
    this.successCount = 0;
    this.failCount = 0;
    this.submitted = false;
    this.fileName = '';
  }
}
