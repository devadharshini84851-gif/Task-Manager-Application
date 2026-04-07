import { Injectable } from '@angular/core';
import { CanActivate, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Injectable({ providedIn: 'root' })
export class AdminGuard implements CanActivate {
  constructor(private authService: AuthService, private router: Router) {}

  canActivate(): boolean {
    if (this.authService.isLoggedIn() && this.authService.isAdmin()) {
      return true;
    }
    if (this.authService.isLoggedIn()) {
      const role = this.authService.getUser()?.role;
      if (role === 'Assignee') {
        this.router.navigate(['/assignee']);
      } else if (role === 'Creator') {
        this.router.navigate(['/creator']);
      } else {
        this.authService.logout();
        this.router.navigate(['/login']);
      }
    } else {
      this.router.navigate(['/login']);
    }
    return false;
  }
}
