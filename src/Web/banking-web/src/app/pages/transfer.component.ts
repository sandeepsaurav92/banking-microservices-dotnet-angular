import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Account, Beneficiary } from '../models';
import { BankingService } from '../services/banking.service';

@Component({
  selector: 'app-transfer', standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="container"><div class="card">
      <p><a routerLink="/dashboard">&larr; Back to accounts</a></p>
      <h2>Transfer money</h2>
      <label>From account
        <select [(ngModel)]="fromAccountId">
          <option *ngFor="let a of accounts" [value]="a.id">
            {{ a.accountNumber }} ({{ a.balance | currency:a.currency }})
          </option>
        </select></label>
      <label>To beneficiary (optional)
        <select [(ngModel)]="beneficiaryId">
          <option value="">-- type account ID below instead --</option>
          <option *ngFor="let b of beneficiaries" [value]="b.id">{{ b.name }}</option>
        </select></label>
      <label>To account ID <input [(ngModel)]="toAccountId"
        placeholder="Destination account GUID"></label>
      <label>Amount <input type="number" [(ngModel)]="amount"></label>
      <div *ngIf="amount > 50000">
        <p>Large transfer: an OTP will be sent to your email and mobile.</p>
        <button type="button" (click)="sendOtp()">Send OTP</button>
        <label>OTP code <input [(ngModel)]="otpCode" placeholder="6-digit OTP"></label>
      </div>
      <p class="error" *ngIf="error">{{ error }}</p>
      <p *ngIf="success">{{ success }}</p>
      <button (click)="submit()" [disabled]="busy">Transfer</button>
    </div></div>`
})
export class TransferComponent implements OnInit {
  accounts: Account[] = []; beneficiaries: Beneficiary[] = [];
  fromAccountId = ''; toAccountId = ''; beneficiaryId = ''; otpCode = '';
  amount = 0; error = ''; success = ''; busy = false;
  constructor(private banking: BankingService) {}
  ngOnInit(): void {
    this.banking.getMyAccounts().subscribe(r => {
      this.accounts = r.data;
      if (r.data.length > 0) this.fromAccountId = r.data[0].id;
    });
    this.banking.getBeneficiaries().subscribe(r => this.beneficiaries = r.data);
  }
  sendOtp(): void {
    this.banking.sendOtp().subscribe({
      next: () => this.success = 'OTP sent. Valid for 5 minutes.',
      error: () => this.error = 'Could not send OTP.' });
  }
  submit(): void {
    this.busy = true; this.error = ''; this.success = '';
    const call = this.beneficiaryId
      ? this.banking.transferToBeneficiary(this.fromAccountId, this.beneficiaryId,
          this.amount, this.otpCode || undefined)
      : this.banking.transfer(this.fromAccountId, this.toAccountId, this.amount,
          this.otpCode || undefined);
    call.subscribe({
      next: () => { this.success = 'Transfer successful.'; this.busy = false; },
      error: e => { this.error = e?.error?.message ?? 'Transfer failed.'; this.busy = false; }
    });
  }
}
