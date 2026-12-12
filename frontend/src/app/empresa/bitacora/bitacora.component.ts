import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BadgePipe } from '../../core/badge.pipe';
import { ApiService, FilaBitacora, Practica, aFilaBitacora } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

// [COMO FUNCIONA] Valida las horas del practicante y registra su evaluacion final
@Component({
  selector: 'app-empresa-bitacora',
  standalone: true,
  imports: [CommonModule, FormsModule, BadgePipe],
  templateUrl: './bitacora.component.html'
})
export class EmpresaBitacoraComponent implements OnInit {
  private api = inject(ApiService);
  practicas: Practica[] = [];
  practicaId = '';
  entradas: FilaBitacora[] = [];
  rechazando: FilaBitacora | null = null;
  comentario = '';
  evaluacion = { nota: null as number | null, comentario: '' };
  evaluacionGuardada = false;
  error = '';

  get practicante() { return this.practicas.find(p => p.id === this.practicaId)?.studentName ?? '—'; }

  ngOnInit() {
    // [API] Carga los practicantes en curso
    this.api.practicas('EnCurso').subscribe({
      next: l => { this.practicas = l; this.cambiarPractica(l[0]?.id ?? ''); },
      error: e => (this.error = mensajeError(e))
    });
  }

  // Cambia de practicante y carga su bitacora
  cambiarPractica(id: string) {
    this.practicaId = id;
    this.entradas = [];
    this.rechazando = null;
    this.evaluacion = { nota: null, comentario: '' };
    this.evaluacionGuardada = !!this.practicas.find(p => p.id === id)?.finalEvaluation;
    if (!id) return;
    // [API] Carga la bitacora del practicante
    this.api.bitacora(id).subscribe({
      next: l => (this.entradas = l.map(aFilaBitacora)),
      error: e => (this.error = mensajeError(e))
    });
  }

  // Una vez validada, la actividad ya no se puede modificar
  validar(e: FilaBitacora) {
    this.error = '';
    // [API] Valida la actividad
    this.api.validarEntrada(e.id).subscribe({
      next: r => Object.assign(e, aFilaBitacora(r)),
      error: err => (this.error = mensajeError(err))
    });
  }

  abrirRechazo(e: FilaBitacora) { this.rechazando = e; this.comentario = ''; }

  confirmarRechazo() {
    // El comentario es obligatorio
    if (!this.rechazando || !this.comentario.trim()) return;
    const e = this.rechazando;
    // [API] Rechaza la actividad con su comentario
    this.api.rechazarEntrada(e.id, this.comentario.trim()).subscribe({
      next: r => { Object.assign(e, aFilaBitacora(r)); this.rechazando = null; },
      error: err => (this.error = mensajeError(err))
    });
  }

  guardarEvaluacion() {
    if (this.evaluacion.nota === null || !this.practicaId) return;
    this.error = '';
    // [API] Registra la evaluacion final
    this.api.evaluar(this.practicaId, this.evaluacion.comentario.trim(), this.evaluacion.nota).subscribe({
      next: p => {
        const i = this.practicas.findIndex(x => x.id === p.id);
        if (i >= 0) this.practicas[i] = p;
        this.evaluacionGuardada = true;
      },
      error: err => (this.error = mensajeError(err))
    });
  }
}