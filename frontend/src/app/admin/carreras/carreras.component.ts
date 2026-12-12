import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

// [COMO FUNCIONA] Define las horas que debe completar cada carrera
@Component({
  selector: 'app-admin-carreras',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './carreras.component.html'
})
export class AdminCarrerasComponent implements OnInit {
  private api = inject(ApiService);
  carreras: { carrera: string; horas: number | null }[] = [];
  nueva = { carrera: '', horas: null as number | null };
  guardado = false;
  error = '';

  ngOnInit() {
    // [API] Carga las carreras
    this.api.carreras().subscribe({
      next: l => (this.carreras = l.map(c => ({ carrera: c.career, horas: c.requiredHours }))),
      error: e => (this.error = mensajeError(e))
    });
  }

  // Agrega una carrera nueva a la lista
  agregar() {
    if (!this.nueva.carrera.trim() || !this.nueva.horas) return;
    this.carreras.push({ carrera: this.nueva.carrera.trim(), horas: this.nueva.horas });
    this.nueva = { carrera: '', horas: null };
  }

  guardar() {
    this.error = '';
    // [API] Guarda las horas de cada carrera
    const peticiones = this.carreras.filter(c => c.horas).map(c => this.api.guardarCarrera(c.carrera, c.horas!));
    if (!peticiones.length) return;
    forkJoin(peticiones).subscribe({
      next: () => { this.guardado = true; setTimeout(() => (this.guardado = false), 2500); },
      error: e => (this.error = mensajeError(e))
    });
  }
}