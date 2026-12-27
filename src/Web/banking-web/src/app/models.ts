export interface ApiResponse<T> { success: boolean; data: T; message?: string; }
export interface AuthResponse { token: string; expiresAtUtc: string; email: string; role: string; refreshToken: string; }
export interface Account {
  id: string; accountNumber: string; type: string; balance: number;
  currency: string; status: string; createdAtUtc: string;
}
export interface BankTransaction {
  id: string; accountId: string; counterpartyAccountId?: string; type: string;
  amount: number; balanceAfter: number; status: string;
  description?: string; createdAtUtc: string;
}
export interface Beneficiary {
  id: string; name: string; destinationAccountId: string; createdAtUtc: string;
}
export interface AdminUser {
  id: string; fullName: string; email: string; phoneNumber?: string;
  role: string; createdAtUtc: string;
}
