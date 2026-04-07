import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AssigneeRoutingModule } from './assignee-routing.module';
import { SharedModule } from '../shared/shared.module';
import { LayoutComponent } from './layout/layout.component';
import { DashboardComponent } from './dashboard/dashboard.component';
import { ManageTasksComponent } from './manage-tasks/manage-tasks.component';
import { ReportsComponent } from './reports/reports.component';
import { ProfileComponent } from './profile/profile.component';

@NgModule({
  declarations: [
    LayoutComponent,
    DashboardComponent,
    ManageTasksComponent,
    ReportsComponent,
    ProfileComponent
  ],
  imports: [
    CommonModule,
    FormsModule,
    SharedModule,
    AssigneeRoutingModule
  ]
})
export class AssigneeModule {}
