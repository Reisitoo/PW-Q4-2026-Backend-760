import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

// Estructura de los reportes que devuelve el backend
export interface ReportSummary {
  positionsPublished: number; positionsFull: number; positionsWithVacancy: number;
  slotsTotal: number; slotsFilled: number; slotsVacant: number;
  studentsEnabled: number; studentsPlaced: number; studentsUnplaced: number;
  placementRate: number; applicationsTotal: number;
}
export interface CareerPositions { career: string; positionsTotal: number; positionsPublished: number; slotsTotal: number; slotsFilled: number; slotsVacant: number; }
export interface CareerPlacement { career: string; enabled: number; placed: number; unplaced: number; placementRate: number; }
export interface CountItem { key: string; label: string; count: number; }
export interface TrendPoint { period: string; positionsPublished: number; applications: number; placements: number; }
export interface Trends { granularity: string; points: TrendPoint[]; }
export interface Dashboard {
  summary: ReportSummary;
  positionsByCareer: CareerPositions[];
  placementByCareer: CareerPlacement[];
  studentsByStatus: CountItem[];
  applicationsByStatus: CountItem[];
}
export interface ReportesFiltro { career?: string; companyId?: string; from?: string; to?: string; }

// [COMO FUNCIONA] Datos del dashboard del administrador
@Injectable({ providedIn: 'root' })
export class ReportesService {
  private http = inject(HttpClient);
  private base = `${environment.apiUrl}/reportes`;   // [BACKEND] Direccion base de reportes

  // Arma los filtros de la consulta
  private params(f: ReportesFiltro): HttpParams {
    let p = new HttpParams();
    if (f.career) p = p.set('Career', f.career);
    if (f.companyId) p = p.set('CompanyId', f.companyId);
    if (f.from) p = p.set('From', f.from);
    if (f.to) p = p.set('To', f.to);
    return p;
  }

  // [API] Obtiene los datos del dashboard
  dashboard(f: ReportesFiltro): Observable<Dashboard> {
    return this.http.get<Dashboard>(`${this.base}/dashboard`, { params: this.params(f) });
  }

  // [API] Obtiene la tendencia (semanal o mensual)
  tendencia(f: ReportesFiltro, granularidad: 'week' | 'month' = 'week'): Observable<Trends> {
    return this.http.get<Trends>(`${this.base}/Actualidad`, {
      params: this.params(f).set('Semanal', granularidad)
    });
  }
}