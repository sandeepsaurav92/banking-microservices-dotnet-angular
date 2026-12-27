import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { Account, AdminUser, ApiResponse, BankTransaction, Beneficiary } from '../models';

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
  transfer(fromAccountId: string, toAccountId: string, amount: number, otpCode?: string)
      : Observable<ApiResponse<BankTransaction>> {
    return this.http.post<ApiResponse<BankTransaction>>(
      `${this.base}/api/transactions/transfer`,
      { fromAccountId, toAccountId, amount, otpCode });
  }
  sendOtp(): Observable<ApiResponse<object>> {
    return this.http.post<ApiResponse<object>>(
      `${this.base}/api/transactions/otp/send`, {});
  }
  getBeneficiaries(): Observable<ApiResponse<Beneficiary[]>> {
    return this.http.get<ApiResponse<Beneficiary[]>>(`${this.base}/api/beneficiaries`);
  }
  addBeneficiary(name: string, destinationAccountId: string)
      : Observable<ApiResponse<Beneficiary>> {
    return this.http.post<ApiResponse<Beneficiary>>(
      `${this.base}/api/beneficiaries`, { name, destinationAccountId });
  }
  deleteBeneficiary(id: string): Observable<ApiResponse<object>> {
    return this.http.delete<ApiResponse<object>>(`${this.base}/api/beneficiaries/${id}`);
  }
  transferToBeneficiary(fromAccountId: string, beneficiaryId: string,
      amount: number, otpCode?: string): Observable<ApiResponse<BankTransaction>> {
    return this.http.post<ApiResponse<BankTransaction>>(
      `${this.base}/api/transactions/transfer-to-beneficiary`,
      { fromAccountId, beneficiaryId, amount, otpCode });
  }
  downloadStatement(accountId: string): Observable<Blob> {
    return this.http.get(
      `${this.base}/api/transactions/account/${accountId}/statement`,
      { responseType: 'blob' });
  }
  // Admin dashboard
  getAdminUsers(): Observable<ApiResponse<AdminUser[]>> {
    return this.http.get<ApiResponse<AdminUser[]>>(`${this.base}/api/admin/users`);
  }
  getAdminTransactions(): Observable<ApiResponse<BankTransaction[]>> {
    return this.http.get<ApiResponse<BankTransaction[]>>(
      `${this.base}/api/admin/transactions?take=50`);
  }
}
