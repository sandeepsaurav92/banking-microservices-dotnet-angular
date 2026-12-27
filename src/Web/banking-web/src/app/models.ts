export interface ApiResponse<T> { success: boolean; data: T; message?: string; }
export interface AuthResponse { token: string; expiresAtUtc: string; email: string; role: string; }
export interface Account {
  id: string; accountNumber: string; type: string; balance: number;
  currency: string; status: string; createdAtUtc: string;
}
export interface BankTransaction {
  id: string; accountId: string; counterpartyAccountId?: string; type: string;
  amount: number; balanceAfter: number; status: string;
  description?: string; createdAtUtc: string;
}
