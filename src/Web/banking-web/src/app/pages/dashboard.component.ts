import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Account } from '../models';
import { AuthService } from '../services/auth.service';
import { BankingService } from '../services/banking.service';

@Component({
  selector: 'app-dashboard', standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="page-head">
      <h2>Welcome, {{ auth.displayName }}</h2>
      <p>Here is an overview of your NovaBank accounts.</p>
    </div>
    <p class="error" *ngIf="error">{{ error }}</p>

    <section class="balance-hero">
      <div class="lbl">Total Balance</div>
      <div class="amt">{{ totalBalance | currency:'INR' }}</div>
      <div class="sub">Across {{ accounts.length }} account(s) &middot; updated just now</div>
    </section>

    <div class="quick-grid">
      <a class="quick-tile" routerLink="/transfer">
        <div class="quick-ico"><svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M4 7h13M13 3l4 4-4 4M20 17H7M11 13l-4 4 4 4"/></svg></div>
        Transfer Money<small>To account or beneficiary</small></a>
      <a class="quick-tile" routerLink="/beneficiaries">
        <div class="quick-ico"><svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><circle cx="9" cy="8" r="3.5"/><path d="M2.5 20c.8-3.2 3.4-5 6.5-5s5.7 1.8 6.5 5M16 5.2a3.5 3.5 0 0 1 0 5.9M18.6 15.4c1.6.7 2.6 2.2 3 4.6"/></svg></div>
        Beneficiaries<small>Manage your payees</small></a>
      <a class="quick-tile" [routerLink]="accounts.length ? ['/accounts', accounts[0].id] : '/dashboard'">
        <div class="quick-ico"><svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M6 2h9l5 5v15H6z"/><path d="M14 2v6h6M9 13h6M9 17h6"/></svg></div>
        Statement<small>History &amp; CSV download</small></a>
      <a class="quick-tile" routerLink="/admin" *ngIf="isAdmin">
        <div class="quick-ico"><svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3l7 3v5c0 4.6-3 8.4-7 10-4-1.6-7-5.4-7-10V6l7-3Z"/><path d="m9 12 2 2 4-4"/></svg></div>
        Admin<small>Platform overview</small></a>
      <a class="quick-tile" routerLink="/transfer" *ngIf="!isAdmin">
        <div class="quick-ico"><svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><rect x="3" y="6" width="18" height="13" rx="2"/><path d="M3 10h18M7 15h4"/></svg></div>
        Pay &amp; Transfer<small>OTP-secured payments</small></a>
    </div>

    <h3>My Accounts</h3>
    <div class="account-grid">
      <div class="account-card" [class.current]="a.type === 'Current'" *ngFor="let a of accounts">
        <div class="row"><span class="type">{{ a.type }} Account</span>
          <span class="pill" [class.pill-green]="a.status === 'Active'"
            [class.pill-amber]="a.status !== 'Active'">{{ a.status }}</span></div>
        <div class="num">A/C {{ a.accountNumber }}</div>
        <div class="bal">{{ a.balance | currency:a.currency }}</div>
        <div class="actions">
          <a class="btn" [routerLink]="['/accounts', a.id]">View Transactions</a>
          <a class="btn btn-ghost" routerLink="/transfer">Transfer</a>
        </div>
      </div>
      <div class="card empty" *ngIf="accounts.length === 0 && !error">
        No accounts yet — open your first account below.</div>
    </div>

    <div class="card">
      <h3>Open a New Account</h3>
      <div class="grid-2">
        <label>Account Type
          <select [(ngModel)]="newType">
            <option [ngValue]="0">Savings</option>
            <option [ngValue]="1">Current</option>
          </select></label>
        <label>Opening Balance (INR) <input type="number" [(ngModel)]="openingBalance"></label>
      </div>
      <button class="btn-red" (click)="create()">Create Account</button>
    </div>`
})
export class DashboardComponent implements OnInit {
  accounts: Account[] = []; error = ''; isAdmin = false;
  newType = 0; openingBalance = 0;
  constructor(private banking: BankingService, public auth: AuthService,
              private router: Router) {}
  get totalBalance(): number {
    return this.accounts.reduce((sum, a) => sum + a.balance, 0);
  }
  ngOnInit(): void { this.isAdmin = this.auth.isAdmin; this.load(); }
  load(): void {
    this.banking.getMyAccounts().subscribe({
      next: r => this.accounts = r.data,
      error: () => this.error = 'Could not load accounts. Is the gateway running?'
    });
  }
  create(): void {
    this.banking.createAccount(this.newType, this.openingBalance)
      .subscribe({ next: () => this.load(),
                   error: e => this.error = e?.error?.message ?? 'Create failed.' });
  }
  logout(): void { this.auth.logout(); this.router.navigate(['/login']); }
}
