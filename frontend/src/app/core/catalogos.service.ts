import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface CarreraReq { id: string; career: string; requiredHours: number; }
export interface Empresa { id: string; name: string; status: string; isActive: boolean; }

// [COMO FUNCIONA] Listas para los filtros
@Injectable({ providedIn: 'root' })
export class CatalogosService {
  private http = inject(HttpClient);

  // [API] Obtiene las carreras
  carreras(): Observable<CarreraReq[]> {
    return this.http.get<CarreraReq[]>(`${environment.apiUrl}/requerimientos-carrera`);
  }
  // [API] Obtiene las empresas ([ROLES] solo admin)
  empresas(): Observable<Empresa[]> {
    return this.http.get<Empresa[]>(`${environment.apiUrl}/companies`);
  }
}