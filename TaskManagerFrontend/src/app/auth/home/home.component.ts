import { Component } from '@angular/core';
import { Router } from '@angular/router';

@Component({
  selector: 'app-home',
  templateUrl: './home.component.html',
  styleUrls: ['./home.component.scss'],
  standalone: false
})
export class HomeComponent {
  animationDone = false;

  constructor(private router: Router) {}

  onAnimationComplete(): void {
    this.animationDone = true;
  }

  enterLogin(): void {
    this.router.navigate(['/login']);
  }
}
