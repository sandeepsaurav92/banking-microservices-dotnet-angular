import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Component({
  selector: 'app-register', standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="auth-wrap">
      <section class="auth-brand">
        <div class="brand-row">
          <div class="brand-mark">
            <svg width="26" height="26" viewBox="0 0 24 24" fill="none">
              <path d="M3 21h18M4 18h16M6 18v-7M10 18v-7M14 18v-7M18 18v-7M12 3 3 9h18L12 3Z"
                stroke="#004c8f" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>
              <circle cx="12" cy="6.2" r="1.4" fill="#ed232a"/></svg>
          </div>
          <div><div class="brand-name">Nova<span>Bank</span></div>
          <div class="brand-tag">Digital Banking</div></div>
        </div>
        <h1>Open your account<br>in <em>minutes.</em></h1>
        <p>Register once and get instant access to savings &amp; current accounts,
           transfers, beneficiaries and downloadable statements.</p>
        <div class="auth-points">
          <div class="auth-point">
            <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round"><path d="M4 7h13M13 3l4 4-4 4M20 17H7M11 13l-4 4 4 4"/></svg>
            <div><b>Free instant transfers</b><span>Daily limit protection built in</span></div>
          </div>
          <div class="auth-point">
            <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round"><rect x="3" y="5" width="18" height="14" rx="2"/><path d="m3 7 9 6 9-6"/></svg>
            <div><b>Email &amp; SMS alerts</b><span>Welcome mail and transaction alerts</span></div>
          </div>
          <div class="auth-point">
            <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3l7 3v5c0 4.6-3 8.4-7 10-4-1.6-7-5.4-7-10V6l7-3Z"/><path d="m9 12 2 2 4-4"/></svg>
            <div><b>Bank-grade security</b><span>BCrypt passwords, Key Vault secrets</span></div>
          </div>
        </div>
      </section>
      <section class="auth-form">
        <div class="auth-card">
          <h2>Create account</h2>
          <p class="sub">Join NovaBank digital banking</p>
          <label>Full name <input [(ngModel)]="fullName" placeholder="Your full name"></label>
          <label>Email <input type="email" [(ngModel)]="email" placeholder="you@example.com"></label>
          <label>Password (min 8 characters) <input type="password" [(ngModel)]="password" placeholder="Create a strong password"></label>
          <label>Mobile number (for SMS alerts) <input [(ngModel)]="phoneNumber" placeholder="+91..."></label>
          <p class="error" *ngIf="error">{{ error }}</p>
          <button class="btn-red btn-block" (click)="submit()" [disabled]="busy">
            {{ busy ? 'Creating...' : 'Register' }}</button>
          <p class="auth-foot">Already registered? <a routerLink="/login">Login</a></p>
          <div class="secure-note">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="5" y="11" width="14" height="9" rx="2"/><path d="M8 11V8a4 4 0 0 1 8 0v3"/></svg>
            Your data stays encrypted &middot; secrets in Azure Key Vault
          </div>
        </div>
      </section>
    </div>`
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
