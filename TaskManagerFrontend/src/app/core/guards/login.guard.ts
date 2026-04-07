import { Injectable } from '@angular/core';
import { CanActivate, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Injectable({ providedIn: 'root' })
export class LoginGuard implements CanActivate {
  constructor(private authService: AuthService, private router: Router) {}

  canActivate(): boolean {
    if (this.authService.isLoggedIn()) {
      if (this.authService.isFirstTimeLogin()) {
        this.router.navigate(['/change-password']);
        return false;
      }
      const role = this.authService.getUser()?.role;
      if (role === 'Admin') {
        this.router.navigate(['/admin']);
        return false;
      } else if (role === 'Assignee') {
        this.router.navigate(['/assignee']);
        return false;
      } else if (role === 'Creator') {
        this.router.navigate(['/creator']);
        return false;
      }
      this.authService.logout();
      return true;
    }
    return true;
  }
}
