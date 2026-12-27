import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BankTransaction } from '../models';
import { BankingService } from '../services/banking.service';

@Component({
  selector: 'app-account-detail', standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <a class="back-link" routerLink="/dashboard">&larr; Back to accounts</a>
    <div class="page-head">
      <h2>Account Transactions</h2>
      <p>Deposit, withdraw and download your statement.</p>
    </div>
    <p class="error" *ngIf="error">{{ error }}</p>
    <div class="card">
      <h3>Deposit / Withdraw</h3>
      <div class="grid-2">
        <label>Amount (INR) <input type="number" [(ngModel)]="amount" placeholder="Enter amount"></label>
        <div style="display:flex;gap:.6rem;align-items:flex-end;padding-bottom:1.05rem;flex-wrap:wrap">
          <button (click)="deposit()">Deposit</button>
          <button class="btn-red" (click)="withdraw()">Withdraw</button>
          <button class="btn-ghost" (click)="downloadStatement()">Download Statement (CSV)</button>
        </div>
      </div>
    </div>
    <div class="card">
      <h3>Transaction History</h3>
      <table>
        <thead><tr><th>Date</th><th>Type</th><th>Description</th><th>Status</th>
          <th style="text-align:right">Amount</th><th style="text-align:right">Balance After</th></tr></thead>
        <tbody>
          <tr *ngFor="let t of transactions">
            <td>{{ t.createdAtUtc | date:'mediumDate' }}<br>
              <span class="muted small">{{ t.createdAtUtc | date:'shortTime' }}</span></td>
            <td><span class="pill" [class.pill-green]="t.type === 'Deposit'"
              [class.pill-red]="t.type === 'Withdrawal'"
              [class.pill-blue]="t.type !== 'Deposit' && t.type !== 'Withdrawal'">{{ t.type }}</span></td>
            <td class="muted">{{ t.description || '—' }}</td>
            <td><span class="pill pill-green">{{ t.status }}</span></td>
            <td style="text-align:right" [class.amount-pos]="t.type === 'Deposit'"
              [class.amount-neg]="t.type !== 'Deposit'">
              {{ t.type === 'Deposit' ? '+' : '-' }}{{ t.amount | number:'1.2-2' }}</td>
            <td style="text-align:right;font-weight:700">{{ t.balanceAfter | number:'1.2-2' }}</td>
          </tr>
        </tbody>
      </table>
      <p class="empty" *ngIf="transactions.length === 0">No transactions yet.</p>
    </div>`
})
export class AccountDetailComponent implements OnInit {
  accountId = ''; transactions: BankTransaction[] = [];
  amount = 0; error = '';
  constructor(private route: ActivatedRoute, private banking: BankingService) {}
  ngOnInit(): void {
    this.accountId = this.route.snapshot.paramMap.get('id') ?? '';
    this.load();
  }
  load(): void {
    this.banking.getHistory(this.accountId).subscribe({
      next: r => this.transactions = r.data,
      error: () => this.error = 'Could not load transactions.'
    });
  }
  deposit(): void {
    this.banking.deposit(this.accountId, this.amount).subscribe({
      next: () => this.load(),
      error: e => this.error = e?.error?.message ?? 'Deposit failed.' });
  }
  downloadStatement(): void {
    this.banking.downloadStatement(this.accountId).subscribe(blob => {
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url; a.download = `statement-${this.accountId}.csv`; a.click();
      URL.revokeObjectURL(url);
    });
  }
  withdraw(): void {
    this.banking.withdraw(this.accountId, this.amount).subscribe({
      next: () => this.load(),
      error: e => this.error = e?.error?.message ?? 'Withdrawal failed.' });
  }
}
