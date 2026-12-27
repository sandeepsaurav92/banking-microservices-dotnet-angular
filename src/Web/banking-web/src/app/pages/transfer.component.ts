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
    <a class="back-link" routerLink="/dashboard">&larr; Back to accounts</a>
    <div class="page-head">
      <h2>Transfer Money</h2>
      <p>Send money instantly to an account or a saved beneficiary.</p>
    </div>
    <div class="grid-2">
      <div class="card">
        <h3>Transfer Details</h3>
        <label>From Account
          <select [(ngModel)]="fromAccountId">
            <option *ngFor="let a of accounts" [value]="a.id">
              {{ a.type }} &middot; {{ a.accountNumber }} ({{ a.balance | currency:a.currency }})
            </option>
          </select></label>
        <label>To Beneficiary (optional)
          <select [(ngModel)]="beneficiaryId">
            <option value="">-- type account ID below instead --</option>
            <option *ngFor="let b of beneficiaries" [value]="b.id">{{ b.name }}</option>
          </select></label>
        <label>To Account ID <input [(ngModel)]="toAccountId"
          placeholder="Destination account GUID"></label>
        <label>Amount (INR) <input type="number" [(ngModel)]="amount" placeholder="Enter amount"></label>
        <div class="otp-box" *ngIf="amount > 50000">
          <b>Large transfer protection</b>
          <p class="muted small" style="margin:.35rem 0 .8rem">
            Transfers above &#8377;50,000 need an OTP sent to your email and mobile.</p>
          <button type="button" class="btn-ghost" (click)="sendOtp()">Send OTP</button>
          <label style="margin-top:1rem">OTP Code
            <input [(ngModel)]="otpCode" placeholder="6-digit OTP" maxlength="6"></label>
        </div>
        <p class="error" *ngIf="error">{{ error }}</p>
        <p class="success" *ngIf="success">{{ success }}</p>
        <button class="btn-red btn-block" (click)="submit()" [disabled]="busy">
          {{ busy ? 'Processing...' : 'Transfer Now' }}</button>
      </div>
      <div>
        <section class="balance-hero" style="margin-bottom:1.15rem">
          <div class="lbl">Daily Transfer Limit</div>
          <div class="amt" style="font-size:2rem">&#8377;2,00,000</div>
          <div class="sub">OTP required above &#8377;50,000 &middot; email + SMS alert on every transfer</div>
        </section>
        <div class="card">
          <h3>Safe Transfer Tips</h3>
          <p class="muted" style="line-height:1.7;margin:0">
            Always verify the destination account before paying. NovaBank will never
            ask for your OTP, password or PIN over call, SMS or email.</p>
        </div>
      </div>
    </div>`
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
