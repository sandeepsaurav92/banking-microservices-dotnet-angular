import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from './services/auth.service';

/** App shell: blue top header + sidebar on signed-in pages;
    login/register render their own full-screen split layout. */
@Component({
  selector: 'app-root', standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <router-outlet *ngIf="isAuthPage"></router-outlet>
    <div class="shell" *ngIf="!isAuthPage">
      <header class="topbar">
        <div class="brand-mark">
          <svg width="22" height="22" viewBox="0 0 24 24" fill="none">
            <path d="M3 21h18M4 18h16M6 18v-7M10 18v-7M14 18v-7M18 18v-7M12 3 3 9h18L12 3Z"
              stroke="#004c8f" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>
            <circle cx="12" cy="6.2" r="1.4" fill="#ed232a"/>
          </svg>
        </div>
        <div>
          <div class="brand-name">Nova<span>Bank</span></div>
        </div>
        <div class="brand-tag">Digital Banking</div>
        <div class="spacer"></div>
        <div class="user-chip" *ngIf="auth.isLoggedIn">
          <div class="avatar">{{ auth.initials }}</div>
          <div class="who"><b>{{ auth.displayName }}</b><span>{{ auth.role || 'Customer' }}</span></div>
        </div>
        <button class="logout-btn" (click)="logout()" *ngIf="auth.isLoggedIn">Logout</button>
      </header>

      <aside class="sidebar">
        <div class="side-label">Menu</div>
        <a class="side-link" routerLink="/dashboard" routerLinkActive="active">
          <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><rect x="3" y="3" width="8" height="8" rx="2"/><rect x="13" y="3" width="8" height="8" rx="2"/><rect x="3" y="13" width="8" height="8" rx="2"/><rect x="13" y="13" width="8" height="8" rx="2"/></svg>
          Dashboard</a>
        <a class="side-link" routerLink="/transfer" routerLinkActive="active">
          <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M4 7h13M13 3l4 4-4 4M20 17H7M11 13l-4 4 4 4"/></svg>
          Transfer Money</a>
        <a class="side-link" routerLink="/beneficiaries" routerLinkActive="active">
          <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><circle cx="9" cy="8" r="3.5"/><path d="M2.5 20c.8-3.2 3.4-5 6.5-5s5.7 1.8 6.5 5M16 5.2a3.5 3.5 0 0 1 0 5.9M18.6 15.4c1.6.7 2.6 2.2 3 4.6"/></svg>
          Beneficiaries</a>
        <ng-container *ngIf="auth.isAdmin">
          <div class="side-label">Administration</div>
          <a class="side-link" routerLink="/admin" routerLinkActive="active">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3l7 3v5c0 4.6-3 8.4-7 10-4-1.6-7-5.4-7-10V6l7-3Z"/><path d="m9 12 2 2 4-4"/></svg>
            Admin Dashboard</a>
        </ng-container>
        <div class="side-foot">
          <b>Secure Banking</b>
          OTP protection on large transfers, audit-logged commands and encrypted sessions.
        </div>
      </aside>

      <main class="main"><router-outlet></router-outlet></main>
    </div>`
})
export class AppComponent {
  isAuthPage = true;
  constructor(public auth: AuthService, private router: Router) {
    this.router.events.pipe(filter(e => e instanceof NavigationEnd))
      .subscribe(e => {
        const url = (e as NavigationEnd).urlAfterRedirects;
        this.isAuthPage = url.startsWith('/login') || url.startsWith('/register');
      });
  }
  logout(): void { this.auth.logout(); this.router.navigate(['/login']); }
}
