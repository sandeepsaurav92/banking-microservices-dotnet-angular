import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Beneficiary } from '../models';
import { BankingService } from '../services/banking.service';

@Component({
  selector: 'app-beneficiaries', standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <a class="back-link" routerLink="/dashboard">&larr; Back to accounts</a>
    <div class="page-head">
      <h2>Beneficiaries</h2>
      <p>Your saved payees for quick, OTP-secured transfers.</p>
    </div>
    <p class="error" *ngIf="error">{{ error }}</p>
    <div class="bene-grid">
      <div class="bene-card" *ngFor="let b of beneficiaries">
        <div class="bene-head">
          <div class="bene-avatar">{{ b.name.charAt(0) }}</div>
          <div><b>{{ b.name }}</b><br>
            <span class="muted small">Added {{ b.createdAtUtc | date:'mediumDate' }}</span></div>
        </div>
        <p class="muted small" style="word-break:break-all;margin:.2rem 0 1rem">
          Account ID: {{ b.destinationAccountId }}</p>
        <div style="display:flex;gap:.6rem">
          <a class="btn" routerLink="/transfer">Transfer</a>
          <button class="btn-ghost" (click)="remove(b)">Remove</button>
        </div>
      </div>
      <div class="card empty" *ngIf="beneficiaries.length === 0 && !error">
        No beneficiaries yet — add your first payee below.</div>
    </div>
    <div class="card">
      <h3>Add Beneficiary</h3>
      <div class="grid-2">
        <label>Name <input [(ngModel)]="name" placeholder="Payee name"></label>
        <label>Destination Account ID
          <input [(ngModel)]="destinationAccountId" placeholder="Destination account GUID"></label>
      </div>
      <button class="btn-red" (click)="add()">Add Beneficiary</button>
    </div>`
})
export class BeneficiariesComponent implements OnInit {
  beneficiaries: Beneficiary[] = []; name = ''; destinationAccountId = ''; error = '';
  constructor(private banking: BankingService) {}
  ngOnInit(): void { this.load(); }
  load(): void {
    this.banking.getBeneficiaries().subscribe({
      next: r => this.beneficiaries = r.data,
      error: () => this.error = 'Could not load beneficiaries.' });
  }
  add(): void {
    this.banking.addBeneficiary(this.name, this.destinationAccountId).subscribe({
      next: () => { this.name = ''; this.destinationAccountId = ''; this.load(); },
      error: e => this.error = e?.error?.message ?? 'Add failed.' });
  }
  remove(b: Beneficiary): void {
    this.banking.deleteBeneficiary(b.id).subscribe({ next: () => this.load() });
  }
}
