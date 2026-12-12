import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { BadgePipe } from '../../core/badge.pipe';
import { ApiService, Usuario } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

interface FilaEstudiante { id: string; nombre: string; cuenta: string; carrera: string; habilitado: boolean; estado: string; }

// [COMO FUNCIONA] Habilita o desactiva estudiantes y muestra si estan colocados
@Component({
  selector: 'app-admin-estudiantes',
  standalone: true,
  imports: [CommonModule, FormsModule, BadgePipe],
  templateUrl: './estudiantes.component.html'
})
export class AdminEstudiantesComponent implements OnInit {
  private api = inject(ApiService);
  carreras: string[] = [];
  estudiantes: FilaEstudiante[] = [];
  busqueda = '';
  fCarrera = '';
  error = '';

  ngOnInit() {
    forkJoin({
      users: this.api.estudiantes(),     // [API] Carga los estudiantes
      practicas: this.api.practicas(),   // [API] Carga las practicas
      carreras: this.api.carreras()      // [API] Carga las carreras
    }).subscribe({
      next: ({ users, practicas, carreras }) => {
        this.carreras = carreras.map(c => c.career);
        // Con practica asignada = colocado
        const colocados = new Set(practicas.map(p => p.studentId));
        this.estudiantes = users.map(u => this.aFila(u, colocados.has(u.id)));
      },
      error: e => (this.error = mensajeError(e))
    });
  }

  // Prepara los datos del estudiante para la tabla
  private aFila(u: Usuario, colocado: boolean): FilaEstudiante {
    return {
      id: u.id, nombre: u.fullName, cuenta: u.accountNumber ?? '', carrera: u.career ?? '',
      habilitado: u.isEnabledForInternship, estado: colocado ? 'Colocado' : 'Sin colocar'
    };
  }

  get filtrados() {
    return this.estudiantes.filter(e =>
      (!this.fCarrera || e.carrera === this.fCarrera) &&
      (!this.busqueda || (e.nombre + e.cuenta).toLowerCase().includes(this.busqueda.toLowerCase())));
  }

  // Habilita o desactiva al estudiante sin borrar su historial
  alternar(e: FilaEstudiante) {
    this.error = '';
    if (!e.habilitado && (!e.carrera || !e.cuenta)) {
      this.error = 'El estudiante no tiene carrera o número de cuenta registrados.';
      return;
    }
    // [API] Habilita o desactiva al estudiante
    const obs = e.habilitado ? this.api.deshabilitar(e.id) : this.api.habilitar(e.id, e.carrera, e.cuenta);
    obs.subscribe({
      next: u => (e.habilitado = u.isEnabledForInternship),
      error: err => (this.error = mensajeError(err))
    });
  }
}