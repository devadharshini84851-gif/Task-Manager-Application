import { Component, OnInit, OnDestroy, ChangeDetectorRef } from '@angular/core';
import { Subscription } from 'rxjs';
import { Router } from '@angular/router';
import { UserService } from '../../core/services/user.service';
import { VoiceCommandService } from '../../core/services/voice-command.service';
import { CreateUser } from '../../core/models';

@Component({
  selector: 'app-add-user',
  templateUrl: './add-user.component.html',
  styleUrls: ['./add-user.component.scss'],
  standalone: false
})
export class AddUserComponent implements OnInit, OnDestroy {
  private voiceSub!: Subscription;
  user: CreateUser = { fullName: '', email: '', password: '', role: '' };
  loading = false;
  successMessage = '';
  errorMessage = '';

  constructor(private userService: UserService, private voiceCommandService: VoiceCommandService, private cdr: ChangeDetectorRef, private router: Router) {}

  ngOnInit(): void {
    this.generatePassword();

    this.applyVoiceData(this.voiceCommandService.consumeUserFormData());

    this.voiceSub = this.voiceCommandService.userFormData$.subscribe(data => {
      this.applyVoiceData(data);
    });
  }

  ngOnDestroy(): void {
    this.voiceSub?.unsubscribe();
  }

  private applyVoiceData(data: Record<string, string> | null): void {
    if (!data) return;
    if (data['fullName']) this.user.fullName = data['fullName'];
    if (data['email']) this.user.email = data['email'];
    if (data['role']) this.user.role = data['role'];
    this.cdr.markForCheck();
  }

  generatePassword(): void {
    const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789!@#$%';
    const array = new Uint32Array(12);
    crypto.getRandomValues(array);
    this.user.password = Array.from(array, v => chars[v % chars.length]).join('');
  }

  onSubmit(): void {
    this.successMessage = '';
    this.errorMessage = '';
    this.loading = true;

    const tempPassword = this.user.password;

    this.userService.createUser(this.user).subscribe({
      next: (result) => {
        this.loading = false;

        const welcomeUrl = `/welcome?email=${encodeURIComponent(this.user.email)}&p=${encodeURIComponent(tempPassword)}`;
        window.open(welcomeUrl, '_blank');

        this.successMessage = `User created successfully! (ID: ${result.userId})`;
        this.resetForm();
        this.cdr.markForCheck();
        setTimeout(() => this.router.navigate(['/admin/manage-users']), 1500);
      },
      error: (err) => {
        this.loading = false;
        this.errorMessage = err.error?.message || 'Failed to create user.';
        this.cdr.markForCheck();
      }
    });
  }

  resetForm(): void {
    this.user = { fullName: '', email: '', password: '', role: '' };
    this.generatePassword();
  }
}
