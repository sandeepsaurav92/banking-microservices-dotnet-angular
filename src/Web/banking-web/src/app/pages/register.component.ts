import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Component({
  selector: 'app-register', standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="container"><div class="card">
      <h2>Create account</h2>
      <label>Full name <input [(ngModel)]="fullName"></label>
      <label>Email <input type="email" [(ngModel)]="email"></label>
      <label>Password (min 8 characters) <input type="password" [(ngModel)]="password"></label>
      <label>Mobile number (for SMS alerts) <input [(ngModel)]="phoneNumber" placeholder="+91..."></label>
      <p class="error" *ngIf="error">{{ error }}</p>
      <button (click)="submit()" [disabled]="busy">Register</button>
      <p>Already registered? <a routerLink="/login">Login</a></p>
    </div></div>`
})
export class RegisterComponent {
  fullName = ''; email = ''; password = ''; phoneNumber = ''; error = ''; busy = false;
  constructor(private auth: AuthService, private router: Router) {}
  submit(): void {
    this.busy = true; this.error = '';
    this.auth.register(this.fullName, this.email, this.password, this.phoneNumber || undefined).subscribe({
      next: () => this.router.navigate(['/dashboard']),
      error: e => { this.error = e?.error?.message ?? 'Registration failed.'; this.busy = false; }
    });
  }
}
