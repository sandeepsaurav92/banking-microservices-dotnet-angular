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

  constructor(private http: HttpClient) {}

  register(fullName: string, email: string, password: string): Observable<ApiResponse<AuthResponse>> {
    return this.http.post<ApiResponse<AuthResponse>>(`${this.base}/register`,
      { fullName, email, password }).pipe(tap(r => this.save(r.data)));
  }

  login(email: string, password: string): Observable<ApiResponse<AuthResponse>> {
    return this.http.post<ApiResponse<AuthResponse>>(`${this.base}/login`,
      { email, password }).pipe(tap(r => this.save(r.data)));
  }

  logout(): void { localStorage.removeItem(this.tokenKey); }
  get token(): string | null { return localStorage.getItem(this.tokenKey); }
  get isLoggedIn(): boolean { return !!this.token; }
  private save(auth: AuthResponse): void { localStorage.setItem(this.tokenKey, auth.token); }
}
