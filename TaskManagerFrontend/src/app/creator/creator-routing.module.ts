import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { LayoutComponent } from './layout/layout.component';
import { DashboardComponent } from './dashboard/dashboard.component';
import { AddTaskComponent } from './add-task/add-task.component';
import { AddTaskFormComponent } from './add-task-form/add-task-form.component';
import { AddTaskCsvComponent } from './add-task-csv/add-task-csv.component';
import { ManageTasksComponent } from './manage-tasks/manage-tasks.component';
import { ReportsComponent } from './reports/reports.component';
import { ProfileComponent } from './profile/profile.component';

const routes: Routes = [
  {
    path: '',
    component: LayoutComponent,
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard', component: DashboardComponent },
      { path: 'add-task', component: AddTaskComponent },
      { path: 'add-task/form', component: AddTaskFormComponent },
      { path: 'add-task/csv', component: AddTaskCsvComponent },
      { path: 'manage-tasks', component: ManageTasksComponent },
      { path: 'reports', component: ReportsComponent },
      { path: 'profile', component: ProfileComponent }
    ]
  }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class CreatorRoutingModule {}
