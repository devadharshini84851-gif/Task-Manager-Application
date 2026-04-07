import { Component } from '@angular/core';
import { Router } from '@angular/router';

@Component({
  selector: 'app-add-task',
  templateUrl: './add-task.component.html',
  styleUrls: ['./add-task.component.scss'],
  standalone: false
})
export class AddTaskComponent {
  constructor(private router: Router) {}

  goToForm(): void {
    this.router.navigate(['/creator/add-task/form']);
  }

  goToCsv(): void {
    this.router.navigate(['/creator/add-task/csv']);
  }
}
