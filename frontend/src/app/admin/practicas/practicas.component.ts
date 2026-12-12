import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BadgePipe } from '../../core/badge.pipe';
import { ApiService, Practica, textoEstado } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

interface FilaPractica {
  id: string; estudiante: string; carrera: string; empresa: string; puesto: string;
  requeridas: number; evaluada: boolean; nota: number | null; estado: string;
  constancia: boolean; cerrando: boolean;
}
// Prepara los datos de la practica para la tabla
const aFilaPractica = (p: Practica): FilaPractica => ({
  id: p.id, estudiante: p.studentName, carrera: p.career ?? '', empresa: p.companyName, puesto: p.positionTitle,
  requeridas: p.requiredHours, evaluada: !!p.finalEvaluation, nota: p.finalScore ?? null,
  estado: textoEstado(p.status), constancia: p.hasCertificate, cerrando: false
});

// [COMO FUNCIONA] La coordinacion revisa las practicas y cierra las evaluadas para emitir la constancia
@Component({
  selector: 'app-admin-practicas',
  standalone: true,
  imports: [CommonModule, FormsModule, BadgePipe],
  templateUrl: './practicas.component.html'
})
export class AdminPracticasComponent implements OnInit {
  private api = inject(ApiService);
  practicas: FilaPractica[] = [];
  filtro = '';
  mensaje = '';
  error = '';

  ngOnInit() {
    // [API] Carga todas las practicas
    this.api.practicas().subscribe({
      next: l => (this.practicas = l.map(aFilaPractica)),
      error: e => (this.error = mensajeError(e))
    });
  }

  get filtradas() { return this.practicas.filter(p => !this.filtro || p.estado === this.filtro); }
  get enCurso() { return this.practicas.filter(p => p.estado === 'En curso').length; }
  get porCerrar() { return this.practicas.filter(p => p.estado === 'En curso' && p.evaluada).length; }
  get finalizadas() { return this.practicas.filter(p => p.estado === 'Finalizada').length; }

  // Cierra la practica: el backend verifica la evaluacion y las horas validadas, y emite la constancia
  cerrar(p: FilaPractica) {
    if (!confirm('¿Cerrar la práctica de ' + p.estudiante + '? Se emitirá su constancia de finalización.')) return;
    this.error = '';
    this.mensaje = '';
    p.cerrando = true;
    // [API] Cierra la practica
    this.api.cerrarPractica(p.id).subscribe({
      next: r => {
        Object.assign(p, aFilaPractica(r));
        this.mensaje = 'Práctica finalizada. Se emitió la constancia de ' + p.estudiante + '.';
      },
      error: e => { p.cerrando = false; this.error = mensajeError(e); }
    });
  }
}
