import { Component, OnInit } from '@angular/core';

@Component({
  selector: 'app-welcome',
  templateUrl: './welcome.component.html',
  styleUrls: ['./welcome.component.scss'],
  standalone: false
})
export class WelcomeComponent implements OnInit {
  email = '';
  password = '';

  ngOnInit(): void {
    const params = new URLSearchParams(window.location.search);
    this.email = params.get('email') || '';
    this.password = params.get('p') || '';
  }

  closeTab(): void {
    window.close();
  }
}
