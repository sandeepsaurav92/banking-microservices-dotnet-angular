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
    <div class="container">
      <p><a routerLink="/dashboard">&larr; Back to accounts</a></p>
      <h2>Beneficiaries (payees)</h2>
      <p class="error" *ngIf="error">{{ error }}</p>
      <div class="card" *ngFor="let b of beneficiaries">
        <strong>{{ b.name }}</strong><br>
        Account: {{ b.destinationAccountId }}<br>
        <a routerLink="/transfer">Transfer</a> |
        <a href="#" (click)="remove(b); $event.preventDefault()">Remove</a>
      </div>
      <div class="card">
        <h3>Add beneficiary</h3>
        <label>Name <input [(ngModel)]="name"></label>
        <label>Destination account ID <input [(ngModel)]="destinationAccountId"></label>
        <button (click)="add()">Add beneficiary</button>
      </div>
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
