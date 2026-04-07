import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { AuthService } from '../../core/services/auth.service';
import { UserService } from '../../core/services/user.service';
import { UserResponse, UserStats } from '../../core/models';

@Component({
  selector: 'app-assignee-profile',
  templateUrl: './profile.component.html',
  styleUrls: ['./profile.component.scss'],
  standalone: false
})
export class ProfileComponent implements OnInit {
  userDetails: UserResponse | null = null;
  userStats: UserStats | null = null;

  editName = '';
  editLoading = false;
  editSuccess = '';
  editError = '';

  newPassword = '';
  confirmPassword = '';
  pwdLoading = false;
  pwdSuccess = '';
  pwdError = '';

  constructor(
    private authService: AuthService,
    private userService: UserService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    const user = this.authService.getUser();
    if (user) {
      this.userService.getUser(user.userId).subscribe(data => {
        this.userDetails = data;
        this.editName = data.fullName;
        this.cdr.markForCheck();
      });
      this.userService.getUserStats(user.userId).subscribe({
        next: data => { this.userStats = data; this.cdr.markForCheck(); },
        error: () => { this.userStats = null; this.cdr.markForCheck(); }
      });
    }
  }

  getAvatarColor(role: string): string {
    switch (role) {
      case 'Admin': return '#DA291C';
      case 'Creator': return '#62B5E5';
      case 'Assignee': return '#ED8B00';
      default: return '#0076A8';
    }
  }

  getAvatarAnimation(role: string): string {
    switch (role) {
      case 'Admin': return 'avatar-pulse';
      case 'Creator': return 'avatar-spin';
      case 'Assignee': return 'avatar-bounce';
      default: return '';
    }
  }

  getProfileImage(role: string): string {
    const email = this.userDetails?.email?.toLowerCase();
    if (email === 'jyashwitha@gmail.com') return 'assests/Admin2.png';
    if (email === 'sirivoore@gmail.com') return 'assests/Assginee2.png';
    switch (role) {
      case 'Admin': return 'assests/Admin.png';
      case 'Creator': return 'assests/Creator.png';
      case 'Assignee': return 'assests/Assignee.png';
      default: return 'assests/teampic.png';
    }
  }

  updateProfile(): void {
    if (!this.userDetails || !this.editName.trim()) return;
    this.editLoading = true;
    this.editSuccess = '';
    this.editError = '';

    this.userService.updateUser(this.userDetails.id, { fullName: this.editName.trim() }).subscribe({
      next: () => {
        this.userDetails!.fullName = this.editName.trim();
        this.editSuccess = 'Name updated successfully';
        this.editLoading = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.editError = 'Failed to update name';
        this.editLoading = false;
        this.cdr.markForCheck();
      }
    });
  }

  changePassword(): void {
    this.pwdSuccess = '';
    this.pwdError = '';

    if (this.newPassword.length < 8) {
      this.pwdError = 'Password must be at least 8 characters';
      return;
    }
    if (this.newPassword !== this.confirmPassword) {
      this.pwdError = 'Passwords do not match';
      return;
    }

    this.pwdLoading = true;
    this.authService.changePassword({ newPassword: this.newPassword }).subscribe({
      next: () => {
        this.pwdSuccess = 'Password changed successfully';
        this.newPassword = '';
        this.confirmPassword = '';
        this.pwdLoading = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.pwdError = 'Failed to change password';
        this.pwdLoading = false;
        this.cdr.markForCheck();
      }
    });
  }
}
