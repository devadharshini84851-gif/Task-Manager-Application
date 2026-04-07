import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { CreatorRoutingModule } from './creator-routing.module';
import { SharedModule } from '../shared/shared.module';
import { LayoutComponent } from './layout/layout.component';
import { DashboardComponent } from './dashboard/dashboard.component';
import { AddTaskComponent } from './add-task/add-task.component';
import { AddTaskFormComponent } from './add-task-form/add-task-form.component';
import { AddTaskCsvComponent } from './add-task-csv/add-task-csv.component';
import { ManageTasksComponent } from './manage-tasks/manage-tasks.component';
import { ReportsComponent } from './reports/reports.component';
import { ProfileComponent } from './profile/profile.component';

@NgModule({
  declarations: [
    LayoutComponent,
    DashboardComponent,
    AddTaskComponent,
    AddTaskFormComponent,
    AddTaskCsvComponent,
    ManageTasksComponent,
    ReportsComponent,
    ProfileComponent
  ],
  imports: [
    CommonModule,
    FormsModule,
    SharedModule,
    CreatorRoutingModule
  ]
})
export class CreatorModule {}
