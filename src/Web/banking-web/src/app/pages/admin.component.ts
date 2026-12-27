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
    <div class="container">
      <p><a routerLink="/dashboard">&larr; Back</a></p>
      <h2>Admin dashboard</h2>
      <p class="error" *ngIf="error">{{ error }}</p>
      <div class="card">
        <strong>Stats:</strong>
        {{ users.length }} users |
        {{ accounts.length }} accounts |
        total balance {{ totalBalance | number:'1.2-2' }} |
        {{ transactions.length }} recent transactions
      </div>
      <div class="card">
        <h3>Users</h3>
        <table>
          <tr><th>Name</th><th>Email</th><th>Phone</th><th>Role</th></tr>
          <tr *ngFor="let u of users">
            <td>{{ u.fullName }}</td><td>{{ u.email }}</td>
            <td>{{ u.phoneNumber }}</td><td>{{ u.role }}</td>
          </tr>
        </table>
      </div>
      <div class="card">
        <h3>Accounts</h3>
        <table>
          <tr><th>Number</th><th>Type</th><th>Balance</th><th>Status</th></tr>
          <tr *ngFor="let a of accounts">
            <td>{{ a.accountNumber }}</td><td>{{ a.type }}</td>
            <td>{{ a.balance | number:'1.2-2' }}</td><td>{{ a.status }}</td>
          </tr>
        </table>
      </div>
      <div class="card">
        <h3>Recent transactions</h3>
        <table>
          <tr><th>Date</th><th>Type</th><th>Amount</th><th>Balance after</th></tr>
          <tr *ngFor="let t of transactions">
            <td>{{ t.createdAtUtc | date:'short' }}</td><td>{{ t.type }}</td>
            <td>{{ t.amount | number:'1.2-2' }}</td>
            <td>{{ t.balanceAfter | number:'1.2-2' }}</td>
          </tr>
        </table>
      </div>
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
