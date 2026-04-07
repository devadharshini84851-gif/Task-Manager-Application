import { Injectable } from '@angular/core';
import { CanActivate, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Injectable({ providedIn: 'root' })
export class ChangePasswordGuard implements CanActivate {
  constructor(private authService: AuthService, private router: Router) {}

  canActivate(): boolean {
    if (this.authService.isLoggedIn() && this.authService.isFirstTimeLogin()) {
      return true;
    }
    if (this.authService.isLoggedIn()) {
      const role = this.authService.getUser()?.role;
      if (role === 'Admin') {
        this.router.navigate(['/admin']);
      } else if (role === 'Assignee') {
        this.router.navigate(['/assignee']);
      } else if (role === 'Creator') {
        this.router.navigate(['/creator']);
      } else {
        this.router.navigate(['/login']);
      }
      return false;
    }
    this.router.navigate(['/login']);
    return false;
  }
}
