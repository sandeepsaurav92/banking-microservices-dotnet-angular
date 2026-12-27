import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { Account, ApiResponse, BankTransaction } from '../models';

/** Accounts + transactions, always through the API Gateway. */
@Injectable({ providedIn: 'root' })
export class BankingService {
  private readonly base = environment.apiBaseUrl;
  constructor(private http: HttpClient) {}

  getMyAccounts(): Observable<ApiResponse<Account[]>> {
    return this.http.get<ApiResponse<Account[]>>(`${this.base}/api/accounts`);
  }
  createAccount(type: number, openingBalance: number): Observable<ApiResponse<Account>> {
    // type: 0 = Savings, 1 = Current (matches the backend enum)
    return this.http.post<ApiResponse<Account>>(`${this.base}/api/accounts`,
      { type, openingBalance });
  }
  getHistory(accountId: string): Observable<ApiResponse<BankTransaction[]>> {
    return this.http.get<ApiResponse<BankTransaction[]>>(
      `${this.base}/api/transactions/account/${accountId}`);
  }
  deposit(accountId: string, amount: number): Observable<ApiResponse<BankTransaction>> {
    return this.http.post<ApiResponse<BankTransaction>>(
      `${this.base}/api/transactions/deposit`, { accountId, amount });
  }
  withdraw(accountId: string, amount: number): Observable<ApiResponse<BankTransaction>> {
    return this.http.post<ApiResponse<BankTransaction>>(
      `${this.base}/api/transactions/withdraw`, { accountId, amount });
  }
  transfer(fromAccountId: string, toAccountId: string, amount: number)
      : Observable<ApiResponse<BankTransaction>> {
    return this.http.post<ApiResponse<BankTransaction>>(
      `${this.base}/api/transactions/transfer`, { fromAccountId, toAccountId, amount });
  }
}
