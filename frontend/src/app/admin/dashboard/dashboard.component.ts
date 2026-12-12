import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { ChartComponent } from '../../shared/chart/chart.component';
import { ReportesService, ReportesFiltro } from '../../core/reportes.service';
import { CatalogosService, Empresa } from '../../core/catalogos.service';
import { mensajeError } from '../../core/http-error';

// [COMO FUNCIONA] Muestra totales, graficas y tabla de colocacion con filtros
@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, ChartComponent],
  templateUrl: './dashboard.component.html'
})
export class AdminDashboardComponent implements OnInit {
  private reportes = inject(ReportesService);
  private catalogos = inject(CatalogosService);

  carreras: string[] = [];
  empresas: Empresa[] = [];
  filtro = { carrera: '', empresa: '', periodo: 'mes' };
  cargando = false;
  error = '';

  resumen: { label: string; valor: number }[] = [];
  etiquetasCarrera: string[] = [];
  plazasPorCarrera: { label: string; data: number[] }[] = [];
  etiquetasEstado: string[] = [];
  estadoEstudiantes: { label: string; data: number[] }[] = [];
  semanas: string[] = [];
  tendencia: { label: string; data: number[] }[] = [];
  tabla: { carrera: string; plazas: number; colocados: number; tasa: number }[] = [];

  ngOnInit() {
    // [API] Carga las carreras para el filtro
    this.catalogos.carreras().subscribe({ next: c => (this.carreras = c.map(x => x.career)) });
    // [API] Carga las empresas para el filtro
    this.catalogos.empresas().subscribe({
      next: e => (this.empresas = e.filter(x => x.status === 'Aprobada'))
    });
    this.cargar();
  }

  // Carga los datos segun los filtros elegidos
  cargar() {
    this.cargando = true;
    this.error = '';
    const { from, to } = this.rango();
    const f: ReportesFiltro = {
      career: this.filtro.carrera || undefined,
      companyId: this.filtro.empresa || undefined,
      from, to
    };
    // La tendencia necesita al menos 4 semanas
    const fTend: ReportesFiltro = { ...f, from: this.filtro.periodo === 'semana' ? this.hace(27) : from };

    forkJoin({
      dash: this.reportes.dashboard(f),            // [API] Obtiene los datos del dashboard
      tend: this.reportes.tendencia(fTend, 'week') // [API] Obtiene la tendencia semanal
    }).subscribe({
      next: ({ dash, tend }) => {
        const s = dash.summary;
        this.resumen = [
          { label: 'Plazas publicadas', valor: s.positionsPublished },
          { label: 'Plazas ocupadas', valor: s.slotsFilled },
          { label: 'Plazas vacantes', valor: s.slotsVacant },
          { label: 'Estudiantes habilitados', valor: s.studentsEnabled },
          { label: 'Estudiantes colocados', valor: s.studentsPlaced },
          { label: 'Sin colocar', valor: s.studentsUnplaced }
        ];

        this.etiquetasCarrera = dash.positionsByCareer.map(c => c.career);
        this.plazasPorCarrera = [{ label: 'Plazas', data: dash.positionsByCareer.map(c => c.positionsTotal) }];

        this.etiquetasEstado = dash.studentsByStatus.map(x => x.label);
        this.estadoEstudiantes = [{ label: 'Estudiantes', data: dash.studentsByStatus.map(x => x.count) }];

        this.semanas = tend.points.map(p => p.period);
        this.tendencia = [
          { label: 'Plazas', data: tend.points.map(p => p.positionsPublished) },
          { label: 'Postulaciones', data: tend.points.map(p => p.applications) },
          { label: 'Colocaciones', data: tend.points.map(p => p.placements) }
        ];

        // Une plazas y colocacion por carrera
        const nombres = new Set([
          ...dash.positionsByCareer.map(c => c.career),
          ...dash.placementByCareer.map(c => c.career)
        ]);
        this.tabla = [...nombres].map(carrera => ({
          carrera,
          plazas: dash.positionsByCareer.find(c => c.career === carrera)?.positionsTotal ?? 0,
          colocados: dash.placementByCareer.find(c => c.career === carrera)?.placed ?? 0,
          tasa: dash.placementByCareer.find(c => c.career === carrera)?.placementRate ?? 0
        }));
        this.cargando = false;
      },
      error: err => {
        this.cargando = false;
        this.error = mensajeError(err);
      }
    });
  }

  private iso(d: Date) { return d.toLocaleDateString('en-CA'); }
  private hace(dias: number) { const d = new Date(); d.setDate(d.getDate() - dias); return this.iso(d); }

  // Calcula las fechas del periodo elegido
  private rango(): { from: string; to: string } {
    const hoy = new Date();
    let desde: Date;
    if (this.filtro.periodo === 'semana') { desde = new Date(hoy); desde.setDate(hoy.getDate() - 7); }
    else if (this.filtro.periodo === 'trimestre') { desde = new Date(hoy); desde.setMonth(hoy.getMonth() - 3); }
    else { desde = new Date(hoy.getFullYear(), hoy.getMonth(), 1); }
    return { from: this.iso(desde), to: this.iso(hoy) };
  }
}