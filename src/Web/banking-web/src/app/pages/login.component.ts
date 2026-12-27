import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Component({
  selector: 'app-login', standalone: true, imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="container"><div class="card">
      <h2>Login</h2>
      <label>Email <input type="email" [(ngModel)]="email"></label>
      <label>Password <input type="password" [(ngModel)]="password"></label>
      <p class="error" *ngIf="error">{{ error }}</p>
      <button (click)="submit()" [disabled]="busy">Login</button>
      <p>No account? <a routerLink="/register">Register</a></p>
    </div></div>`
})
export class LoginComponent {
  email = ''; password = ''; error = ''; busy = false;
  constructor(private auth: AuthService, private router: Router) {}
  submit(): void {
    this.busy = true; this.error = '';
    this.auth.login(this.email, this.password).subscribe({
      next: () => this.router.navigate(['/dashboard']),
      error: () => { this.error = 'Invalid email or password.'; this.busy = false; }
    });
  }
}
