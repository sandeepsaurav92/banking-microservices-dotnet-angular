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
    <div class="container">
      <h2>My accounts</h2>
      <p>
        <a routerLink="/beneficiaries">Beneficiaries</a> |
        <a routerLink="/transfer">Transfer</a>
        <span *ngIf="isAdmin"> | <a routerLink="/admin">Admin dashboard</a></span>
      </p>
      <p class="error" *ngIf="error">{{ error }}</p>
      <div class="card" *ngFor="let a of accounts">
        <strong>{{ a.accountNumber }}</strong> ({{ a.type }}) - {{ a.status }}<br>
        Balance: {{ a.balance | currency:a.currency }}<br>
        <a [routerLink]="['/accounts', a.id]">View transactions</a> |
        <a routerLink="/transfer">Transfer money</a>
      </div>
      <div class="card">
        <h3>Open a new account</h3>
        <label>Type
          <select [(ngModel)]="newType">
            <option [ngValue]="0">Savings</option>
            <option [ngValue]="1">Current</option>
          </select></label>
        <label>Opening balance <input type="number" [(ngModel)]="openingBalance"></label>
        <button (click)="create()">Create account</button>
      </div>
      <button (click)="logout()">Logout</button>
    </div>`
})
export class DashboardComponent implements OnInit {
  accounts: Account[] = []; error = ''; isAdmin = false;
  newType = 0; openingBalance = 0;
  constructor(private banking: BankingService, private auth: AuthService,
              private router: Router) {}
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
