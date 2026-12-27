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
    <div class="container">
      <p><a routerLink="/dashboard">&larr; Back to accounts</a></p>
      <h2>Transactions</h2>
      <p class="error" *ngIf="error">{{ error }}</p>
      <div class="card">
        <label>Amount <input type="number" [(ngModel)]="amount"></label>
        <button (click)="deposit()">Deposit</button>
        <button (click)="withdraw()" style="margin-left:.5rem">Withdraw</button>
        <button (click)="downloadStatement()" style="margin-left:.5rem">
          Download statement (CSV)</button>
      </div>
      <div class="card">
        <table>
          <tr><th>Date</th><th>Type</th><th>Amount</th><th>Balance after</th></tr>
          <tr *ngFor="let t of transactions">
            <td>{{ t.createdAtUtc | date:'medium' }}</td>
            <td>{{ t.type }}</td>
            <td>{{ t.amount | number:'1.2-2' }}</td>
            <td>{{ t.balanceAfter | number:'1.2-2' }}</td>
          </tr>
        </table>
        <p *ngIf="transactions.length === 0">No transactions yet.</p>
      </div>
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
