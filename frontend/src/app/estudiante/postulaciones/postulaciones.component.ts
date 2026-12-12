import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { BadgePipe } from '../../core/badge.pipe';
import { ApiService, soloFecha } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

// Datos de cada postulacion para la tabla
interface FilaPostulacion { id: string; puesto: string; empresa: string; fecha: string; estado: string; }

// [COMO FUNCIONA] Muestra las postulaciones del estudiante y permite responder las ofertas
@Component({
  selector: 'app-estudiante-postulaciones',
  standalone: true,
  imports: [CommonModule, RouterLink, BadgePipe],
  templateUrl: './postulaciones.component.html'
})
export class EstudiantePostulacionesComponent implements OnInit {
  private api = inject(ApiService);
  mias: FilaPostulacion[] = [];
  mensaje = '';
  error = '';

  ngOnInit() { this.cargar(); }

  // Carga las postulaciones del estudiante
  cargar() {
    // [API] Carga mis postulaciones
    this.api.misPostulaciones().subscribe({
      next: l => (this.mias = l.map(a => ({
        id: a.id, puesto: a.positionTitle, empresa: a.companyName, fecha: soloFecha(a.createdAt), estado: a.status
      }))),
      error: e => (this.error = mensajeError(e))
    });
  }

  // Al aceptar, las demas postulaciones activas se cancelan
  aceptar(p: FilaPostulacion) {
    this.error = '';
    // [API] Acepta la oferta y crea la practica
    this.api.aceptarOferta(p.id).subscribe({
      next: () => {
        this.mensaje = '¡Oferta aceptada! Tu práctica está en curso y las demás postulaciones fueron canceladas.';
        this.cargar();
      },
      error: e => (this.error = mensajeError(e))
    });
  }

  rechazar(p: FilaPostulacion) {
    this.error = '';
    // [API] Rechaza la oferta
    this.api.rechazarOferta(p.id).subscribe({
      next: () => { this.mensaje = 'Rechazaste la oferta.'; this.cargar(); },
      error: e => (this.error = mensajeError(e))
    });
  }
}