import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Component({
  selector: 'app-login', standalone: true, imports: [CommonModule, FormsModule, RouterLink],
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
        <h1>Banking that moves<br>at <em>your speed.</em></h1>
        <p>Accounts, instant transfers, beneficiaries and statements — powered by
           secure .NET microservices behind an API gateway.</p>
        <div class="auth-points">
          <div class="auth-point">
            <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3l7 3v5c0 4.6-3 8.4-7 10-4-1.6-7-5.4-7-10V6l7-3Z"/><path d="m9 12 2 2 4-4"/></svg>
            <div><b>OTP-secured transfers</b><span>Email + SMS OTP for large payments</span></div>
          </div>
          <div class="auth-point">
            <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round"><path d="M13 2 4.5 13.5H11L9.5 22 19 10h-6.5L13 2Z"/></svg>
            <div><b>Instant &amp; always on</b><span>Redis-cached accounts, resilient services</span></div>
          </div>
          <div class="auth-point">
            <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round"><path d="M4 19V5M4 15c3-2 5 1 8-1s5 1 8-1V5c-3 2-5-1-8 1S7 5 4 7"/></svg>
            <div><b>Full audit trail</b><span>Every command logged with correlation ID</span></div>
          </div>
        </div>
      </section>
      <section class="auth-form">
        <div class="auth-card">
          <h2>Welcome back</h2>
          <p class="sub">Login to your NovaBank account</p>
          <label>Email <input type="email" [(ngModel)]="email" placeholder="you@example.com"></label>
          <label>Password <input type="password" [(ngModel)]="password" placeholder="Enter your password"></label>
          <p class="error" *ngIf="error">{{ error }}</p>
          <button class="btn-red btn-block" (click)="submit()" [disabled]="busy">
            {{ busy ? 'Logging in...' : 'Login Securely' }}</button>
          <p class="auth-foot">New to NovaBank? <a routerLink="/register">Open an account</a></p>
          <div class="secure-note">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="5" y="11" width="14" height="9" rx="2"/><path d="M8 11V8a4 4 0 0 1 8 0v3"/></svg>
            256-bit encrypted session &middot; JWT + refresh-token rotation
          </div>
        </div>
      </section>
    </div>`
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
