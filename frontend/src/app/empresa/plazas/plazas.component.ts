import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { BadgePipe } from '../../core/badge.pipe';
import { ApiService, FilaPlaza, aFilaPlaza, textoEstado } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

// [COMO FUNCIONA] Muestra las plazas de la empresa y permite cerrarlas
@Component({
  selector: 'app-empresa-plazas',
  standalone: true,
  imports: [CommonModule, RouterLink, BadgePipe],
  templateUrl: './plazas.component.html'
})
export class EmpresaPlazasComponent implements OnInit {
  private api = inject(ApiService);
  plazas: FilaPlaza[] = [];
  error = '';

  ngOnInit() {
    // [API] Carga las plazas de la empresa
    this.api.plazas().subscribe({
      next: l => (this.plazas = l.map(aFilaPlaza)),
      error: e => (this.error = mensajeError(e))
    });
  }

  // Solo se edita o cierra una plaza sin practicantes en curso
  puedeModificar(p: FilaPlaza) { return p.ocupados === 0; }

  cerrar(p: FilaPlaza) {
    if (!this.puedeModificar(p)) return;
    this.error = '';
    // [API] Cierra la plaza
    this.api.cerrarPlaza(p.id).subscribe({
      next: r => (p.estado = textoEstado(r.status)),
      error: e => (this.error = mensajeError(e))
    });
  }
}