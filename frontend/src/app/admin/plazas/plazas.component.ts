import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { BadgePipe } from '../../core/badge.pipe';
import { ApiService, FilaPlaza, Plaza, aFilaPlaza } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

// [COMO FUNCIONA] Revisa, publica, suspende y cierra las plazas de las empresas
@Component({
  selector: 'app-admin-plazas',
  standalone: true,
  imports: [CommonModule, FormsModule, BadgePipe],
  templateUrl: './plazas.component.html'
})
export class AdminPlazasComponent implements OnInit {
  private api = inject(ApiService);
  plazas: FilaPlaza[] = [];
  filtro = '';
  error = '';

  ngOnInit() {
    // [API] Carga las plazas
    this.api.plazas().subscribe({
      next: l => (this.plazas = l.map(aFilaPlaza)),
      error: e => (this.error = mensajeError(e))
    });
  }

  get filtradas() { return this.plazas.filter(p => !this.filtro || p.estado === this.filtro); }
  get abiertas() { return this.plazas.filter(p => p.estado === 'Publicada').length; }
  get ocupadas() { return this.plazas.filter(p => p.ocupados >= p.cupos).length; }
  get sinPostulantes() { return this.plazas.filter(p => p.postulaciones === 0).length; }

  // Actualiza la plaza con los datos nuevos
  private actualizar(obs: Observable<Plaza>) {
    this.error = '';
    obs.subscribe({
      next: p => {
        const i = this.plazas.findIndex(x => x.id === p.id);
        if (i >= 0) this.plazas[i] = { ...aFilaPlaza(p), postulaciones: this.plazas[i].postulaciones };
      },
      error: e => (this.error = mensajeError(e))
    });
  }

  publicar(p: FilaPlaza) { this.actualizar(this.api.publicarPlaza(p.id)); }   // [API] Publica la plaza
  suspender(p: FilaPlaza) { this.actualizar(this.api.suspenderPlaza(p.id)); } // [API] Suspende la plaza
  cerrar(p: FilaPlaza) { this.actualizar(this.api.cerrarPlaza(p.id)); }       // [API] Cierra la plaza
}