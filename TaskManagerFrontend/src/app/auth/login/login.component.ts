import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-login',
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.scss'],
  standalone: false
})
export class LoginComponent {
  email = '';
  password = '';
  showPassword = false;
  loading = false;
  errorMessage = '';
  submitted = false;
  emailTouched = false;
  passwordTouched = false;

  constructor(private authService: AuthService, private router: Router) {}

  get emailError(): string {
    if (!this.submitted && !this.emailTouched) return '';
    if (!this.email.trim()) return 'Email is required';
    const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    if (!emailPattern.test(this.email.trim())) return 'Enter a valid email address';
    return '';
  }

  get passwordError(): string {
    if (!this.submitted && !this.passwordTouched) return '';
    if (!this.password) return 'Password is required';
    if (this.password.length < 8) return 'Password must be at least 8 characters';
    return '';
  }

  onLogin(): void {
    this.submitted = true;
    this.errorMessage = '';
    if (this.emailError || this.passwordError) return;

    this.loading = true;

    this.authService.login({ email: this.email, password: this.password }).subscribe({
      next: (response) => {
        this.loading = false;
        if (response.firstTimeLogin) {
          this.router.navigate(['/change-password']);
        } else if (response.role === 'Admin') {
          this.router.navigate(['/admin']);
        } else if (response.role === 'Assignee') {
          this.router.navigate(['/assignee']);
        } else if (response.role === 'Creator') {
          this.router.navigate(['/creator']);
        } else {
          this.authService.logout();
          this.errorMessage = 'Your role does not have a dashboard yet.';
        }
      },
      error: (err) => {
        this.loading = false;
        this.errorMessage = err.error?.message || err.error || 'Invalid email or password. Please try again.';
      }
    });
  }
}
