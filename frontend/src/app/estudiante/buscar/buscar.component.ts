import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { BadgePipe } from '../../core/badge.pipe';
import { ApiService, FilaPlaza, aFilaPlaza } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

// [COMO FUNCIONA] Muestra las plazas de la carrera del estudiante y permite postular
@Component({
  selector: 'app-buscar-plazas',
  standalone: true,
  imports: [CommonModule, FormsModule, BadgePipe],
  templateUrl: './buscar.component.html'
})
export class BuscarPlazasComponent implements OnInit {
  private api = inject(ApiService);
  // Solo llegan las plazas publicadas de su carrera
  plazas: FilaPlaza[] = [];
  fModalidad = '';
  fUbicacion = '';

  // Lo define la coordinacion
  habilitado = false;
  // Estado de cada postulacion ya enviada, por plaza
  postuladas: Record<string, string> = {};
  plazaActiva: FilaPlaza | null = null;
  cv?: File;
  carta?: File;
  mensaje = '';
  error = '';
  enviando = false;

  ngOnInit() {
    // [API] Carga las plazas, mis postulaciones y mi estado de habilitacion
    forkJoin({ plazas: this.api.plazas(), mias: this.api.misPostulaciones(), yo: this.api.me() }).subscribe({
      next: ({ plazas, mias, yo }) => {
        this.plazas = plazas.map(aFilaPlaza);
        mias.forEach(a => (this.postuladas[a.positionId] = a.status));
        this.habilitado = yo.isEnabledForInternship;
      },
      error: e => (this.error = mensajeError(e))
    });
  }

  // Plazas que cumplen los filtros
  get filtradas() {
    return this.plazas.filter(p =>
      (!this.fModalidad || p.modalidad === this.fModalidad) &&
      (!this.fUbicacion || p.ubicacion.toLowerCase().includes(this.fUbicacion.toLowerCase())));
  }

  // Abre el formulario de postulacion
  abrir(p: FilaPlaza) { this.plazaActiva = p; this.mensaje = ''; this.cv = undefined; this.carta = undefined; }

  // Guarda el archivo elegido
  archivo(evento: Event, tipo: 'cv' | 'carta') {
    const f = (evento.target as HTMLInputElement).files?.[0];
    if (tipo === 'cv') this.cv = f; else this.carta = f;
  }

  // Envia la postulacion
  enviar() {
    if (!this.plazaActiva) return;
    if (!this.cv) { this.mensaje = 'Adjunta tu currículum.'; return; }
    this.enviando = true;
    // [API] Envia la postulacion con sus documentos
    this.api.postular(this.plazaActiva.id, this.cv, this.carta).subscribe({
      next: a => { this.postuladas[a.positionId] = a.status; this.plazaActiva = null; this.enviando = false; },
      error: e => { this.mensaje = mensajeError(e); this.enviando = false; }
    });
  }
}