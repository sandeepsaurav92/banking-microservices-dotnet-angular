import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { ApiResponse, AuthResponse } from '../models';

/** Handles login/register and stores the JWT issued by the Identity service. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly base = `${environment.apiBaseUrl}/api/auth`;
  private readonly tokenKey = 'banking.jwt';
  private readonly refreshKey = 'banking.refresh';

  constructor(private http: HttpClient) {}

  register(fullName: string, email: string, password: string, phoneNumber?: string): Observable<ApiResponse<AuthResponse>> {
    return this.http.post<ApiResponse<AuthResponse>>(`${this.base}/register`,
      { fullName, email, password, phoneNumber }).pipe(tap(r => this.save(r.data)));
  }

  login(email: string, password: string): Observable<ApiResponse<AuthResponse>> {
    return this.http.post<ApiResponse<AuthResponse>>(`${this.base}/login`,
      { email, password }).pipe(tap(r => this.save(r.data)));
  }

  logout(): void {
    const refreshToken = localStorage.getItem(this.refreshKey);
    if (refreshToken) {
      this.http.post(`${this.base}/logout`, { refreshToken }).subscribe();
    }
    localStorage.removeItem(this.tokenKey);
    localStorage.removeItem(this.refreshKey);
  }
  /** Exchanges the refresh token for a fresh access token (rotation). */
  refresh(): Observable<ApiResponse<AuthResponse>> {
    return this.http.post<ApiResponse<AuthResponse>>(`${this.base}/refresh`,
      { refreshToken: localStorage.getItem(this.refreshKey) })
      .pipe(tap(r => this.save(r.data)));
  }
  /** Role claim decoded from the JWT (for showing/hiding admin UI only;
      the backend always enforces authorization). */
  get role(): string | null {
    const token = this.token;
    if (!token) return null;
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      return payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role']
        ?? payload['role'] ?? null;
    } catch { return null; }
  }
  get isAdmin(): boolean { return this.role === 'Admin'; }
  /** Display-only identity decoded from the JWT (header/sidebar chip). */
  private get claims(): any {
    const token = this.token; if (!token) return {};
    try { return JSON.parse(atob(token.split('.')[1])); } catch { return {}; }
  }
  get displayName(): string {
    const c = this.claims;
    return c['name'] ?? c['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name']
      ?? c['email'] ?? 'Customer';
  }
  get initials(): string {
    return this.displayName.split(/\s+/).map(w => w[0]).slice(0, 2).join('').toUpperCase() || 'C';
  }
  get token(): string | null { return localStorage.getItem(this.tokenKey); }
  get isLoggedIn(): boolean { return !!this.token; }
  private save(auth: AuthResponse): void {
    localStorage.setItem(this.tokenKey, auth.token);
    if (auth.refreshToken) localStorage.setItem(this.refreshKey, auth.refreshToken);
  }
}
