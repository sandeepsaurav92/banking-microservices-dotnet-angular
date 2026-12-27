import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Account, AdminUser, BankTransaction } from '../models';
import { BankingService } from '../services/banking.service';

/** Admin dashboard: platform stats, all users, all accounts, recent transactions. */
@Component({
  selector: 'app-admin', standalone: true,
  imports: [CommonModule, RouterLink],
  template: `
    <a class="back-link" routerLink="/dashboard">&larr; Back to dashboard</a>
    <div class="page-head">
      <h2>Admin Dashboard</h2>
      <p>Platform overview — users, accounts and recent activity.</p>
    </div>
    <p class="error" *ngIf="error">{{ error }}</p>
    <div class="stat-grid">
      <div class="stat-card"><div class="v">{{ users.length }}</div><div class="k">Total Users</div></div>
      <div class="stat-card red"><div class="v">{{ accounts.length }}</div><div class="k">Accounts</div></div>
      <div class="stat-card"><div class="v">{{ totalBalance | currency:'INR':'symbol':'1.0-0' }}</div>
        <div class="k">Total Balance</div></div>
      <div class="stat-card red"><div class="v">{{ transactions.length }}</div>
        <div class="k">Recent Transactions</div></div>
    </div>
    <div class="card">
      <h3>Users</h3>
      <table>
        <thead><tr><th>Name</th><th>Email</th><th>Phone</th><th>Role</th></tr></thead>
        <tbody>
          <tr *ngFor="let u of users">
            <td><b>{{ u.fullName }}</b></td><td>{{ u.email }}</td>
            <td>{{ u.phoneNumber || '—' }}</td>
            <td><span class="pill" [class.pill-red]="u.role === 'Admin'"
              [class.pill-blue]="u.role !== 'Admin'">{{ u.role }}</span></td>
          </tr>
        </tbody>
      </table>
    </div>
    <div class="card">
      <h3>Accounts</h3>
      <table>
        <thead><tr><th>Account Number</th><th>Type</th><th>Status</th>
          <th style="text-align:right">Balance</th></tr></thead>
        <tbody>
          <tr *ngFor="let a of accounts">
            <td>{{ a.accountNumber }}</td><td>{{ a.type }}</td>
            <td><span class="pill pill-green">{{ a.status }}</span></td>
            <td style="text-align:right;font-weight:700">{{ a.balance | number:'1.2-2' }}</td>
          </tr>
        </tbody>
      </table>
    </div>
    <div class="card">
      <h3>Recent Transactions</h3>
      <table>
        <thead><tr><th>Date</th><th>Type</th><th>Status</th>
          <th style="text-align:right">Amount</th><th style="text-align:right">Balance After</th></tr></thead>
        <tbody>
          <tr *ngFor="let t of transactions">
            <td>{{ t.createdAtUtc | date:'short' }}</td>
            <td><span class="pill pill-blue">{{ t.type }}</span></td>
            <td><span class="pill pill-green">{{ t.status }}</span></td>
            <td style="text-align:right;font-weight:700">{{ t.amount | number:'1.2-2' }}</td>
            <td style="text-align:right">{{ t.balanceAfter | number:'1.2-2' }}</td>
          </tr>
        </tbody>
      </table>
    </div>`
})
export class AdminComponent implements OnInit {
  users: AdminUser[] = []; accounts: Account[] = [];
  transactions: BankTransaction[] = []; error = '';
  constructor(private banking: BankingService) {}
  get totalBalance(): number {
    return this.accounts.reduce((sum, a) => sum + a.balance, 0);
  }
  ngOnInit(): void {
    this.banking.getAdminUsers().subscribe({
      next: r => this.users = r.data,
      error: () => this.error = 'Admin data could not be loaded (Admin role required).' });
    this.banking.getMyAccounts().subscribe(r => this.accounts = r.data);
    this.banking.getAdminTransactions().subscribe(r => this.transactions = r.data);
  }
}
