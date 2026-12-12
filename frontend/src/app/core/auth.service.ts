import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';

// [ROLES] Roles del sistema
export type Rol = 'admin' | 'empresa' | 'estudiante';

// Datos del usuario que devuelve el backend
export interface UserDto {
  id: string;
  fullName: string;
  email: string;
  role: string;               // "Admin" | "Empresa" | "Estudiante"
  career?: string | null;
  accountNumber?: string | null;
  companyId?: string | null;
  isEnabledForInternship: boolean;
  requirementsMet: boolean;
  isActive: boolean;
}
export interface AuthResponse { token: string; expiresAt: string; user: UserDto; }

const TOKEN_KEY = 'sigepp_token';
const USER_KEY = 'sigepp_user';

// [COMO FUNCIONA] Maneja la sesion del usuario
@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  private base = `${environment.apiUrl}/auth`;   // [BACKEND] Direccion base de autenticacion

  // Usuario actual
  user = signal<UserDto | null>(this.leerUsuario());

  // [API] Inicia sesion
  login(email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.base}/login`, { email, password })
      .pipe(tap(res => this.guardarSesion(res)));
  }

  // Cierra la sesion
  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    this.user.set(null);
    this.router.navigate(['/login']);
  }

  get token(): string | null { return localStorage.getItem(TOKEN_KEY); }

  // [ROLES] Rol del usuario actual
  get rol(): Rol | null {
    const r = this.user()?.role?.toLowerCase();
    return r === 'admin' || r === 'empresa' || r === 'estudiante' ? r : null;
  }

  // Indica si la sesion sigue vigente
  get estaAutenticado(): boolean {
    const t = this.token;
    if (!t) return false;
    try {
      const payload = JSON.parse(atob(t.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
      return !payload.exp || payload.exp * 1000 > Date.now();
    } catch { return false; }
  }

  // Guarda la sesion
  private guardarSesion(res: AuthResponse) {
    localStorage.setItem(TOKEN_KEY, res.token);
    localStorage.setItem(USER_KEY, JSON.stringify(res.user));
    this.user.set(res.user);
  }

  // Recupera la sesion guardada
  private leerUsuario(): UserDto | null {
    try { return JSON.parse(localStorage.getItem(USER_KEY) ?? 'null'); } catch { return null; }
  }
}