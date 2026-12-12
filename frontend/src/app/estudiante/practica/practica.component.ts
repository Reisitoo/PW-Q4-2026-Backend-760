import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BadgePipe } from '../../core/badge.pipe';
import { ApiService, FilaBitacora, Progreso, aFilaBitacora, textoEstado } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

// [COMO FUNCIONA] Muestra la practica del estudiante, su avance de horas, su bitacora y su constancia
@Component({
  selector: 'app-practica',
  standalone: true,
  imports: [CommonModule, FormsModule, BadgePipe],
  templateUrl: './practica.component.html'
})
export class PracticaComponent implements OnInit {
  private api = inject(ApiService);
  internshipId = '';
  tieneConstancia = false;
  practica = { puesto: '—', empresa: '—', estado: 'Sin práctica', requeridas: 0 };
  entradas: FilaBitacora[] = [];
  progreso: Progreso | null = null;
  nueva: { fecha: string; horas: number | null; descripcion: string } = { fecha: '', horas: null, descripcion: '' };
  enviado = false;
  error = '';

  ngOnInit() {
    // [API] Carga la practica del estudiante
    this.api.misPracticas().subscribe({
      next: l => {
        const p = l.find(x => x.status === 'EnCurso') ?? l[0];
        if (!p) return;
        this.internshipId = p.id;
        this.tieneConstancia = p.hasCertificate;
        this.practica = { puesto: p.positionTitle, empresa: p.companyName, estado: textoEstado(p.status), requeridas: p.requiredHours };
        this.cargarBitacora();
      },
      error: e => (this.error = mensajeError(e))
    });
  }

  // Carga las actividades y el avance de horas
  cargarBitacora() {
    // [API] Carga la bitacora
    this.api.bitacora(this.internshipId).subscribe({
      next: l => (this.entradas = l.map(aFilaBitacora)),
      error: e => (this.error = mensajeError(e))
    });
    // [API] Carga el avance de horas
    this.api.progreso(this.internshipId).subscribe({ next: p => (this.progreso = p), error: () => {} });
  }

  // Totales de horas
  get registradas() { return this.progreso?.registeredHours ?? 0; }
  get validadas() { return this.progreso?.validatedHours ?? 0; }
  get pendientes() { return this.progreso?.pendingHours ?? 0; }

  // Porcentaje de horas validadas
  get porcentaje() {
    return this.practica.requeridas ? Math.min(100, Math.round((this.validadas / this.practica.requeridas) * 100)) : 0;
  }

  // La constancia solo esta disponible al finalizar la practica
  get puedeDescargar() { return this.practica.estado === 'Finalizada' && this.tieneConstancia; }

  // Registra una nueva actividad
  agregar(formulario: any) {
    this.enviado = true;
    this.error = '';
    if (formulario.invalid || !this.nueva.horas || !this.internshipId) return;
    // [API] Registra la actividad en la bitacora
    this.api.crearEntrada(this.internshipId, {
      date: this.nueva.fecha, hours: this.nueva.horas, description: this.nueva.descripcion
    }).subscribe({
      next: () => {
        this.nueva = { fecha: '', horas: null, descripcion: '' };
        this.enviado = false;
        formulario.resetForm(this.nueva);
        this.cargarBitacora();
      },
      error: e => (this.error = mensajeError(e))
    });
  }

  // Descarga la constancia
  descargar() {
    // [API] Obtiene la constancia de finalizacion
    this.api.constancia(this.internshipId).subscribe({
      next: blob => {
        const a = document.createElement('a');
        a.href = URL.createObjectURL(blob);
        a.download = 'constancia.pdf';
        a.click();
        URL.revokeObjectURL(a.href);
      },
      error: e => (this.error = mensajeError(e))
    });
  }
}