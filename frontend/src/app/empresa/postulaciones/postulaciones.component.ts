import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BadgePipe } from '../../core/badge.pipe';
import { ApiService, FilaPlaza, Postulacion, aFilaPlaza, soloFecha } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

interface FilaCandidato {
  id: string; estudiante: string; cuenta: string; carrera: string; fecha: string; estado: string;
  oferta: boolean; hasResume: boolean; hasCoverLetter: boolean;
}
// Prepara los datos del candidato para la tabla
const aFilaCandidato = (a: Postulacion): FilaCandidato => ({
  id: a.id, estudiante: a.studentName, cuenta: a.studentAccountNumber ?? '', carrera: a.studentCareer ?? '',
  fecha: soloFecha(a.createdAt), estado: a.status, oferta: !!a.offerSentAt,
  hasResume: a.hasResume, hasCoverLetter: a.hasCoverLetter
});

// [COMO FUNCIONA] Revisa candidatos de una plaza, cambia su estado y envia ofertas
@Component({
  selector: 'app-empresa-postulaciones',
  standalone: true,
  imports: [CommonModule, FormsModule, BadgePipe],
  templateUrl: './postulaciones.component.html'
})
export class EmpresaPostulacionesComponent implements OnInit {
  private api = inject(ApiService);
  plazas: FilaPlaza[] = [];
  plazaId = '';
  // "Seleccionada" solo se alcanza al enviar la oferta
  estados = ['Preseleccionada', 'Entrevista', 'Rechazada'];
  candidatos: FilaCandidato[] = [];
  detalle: FilaCandidato | null = null;
  mensaje = '';
  error = '';

  ngOnInit() {
    // [API] Carga las plazas publicadas
    this.api.plazas({ status: 'Publicada' }).subscribe({
      next: l => {
        this.plazas = l.map(aFilaPlaza);
        this.plazaId = this.plazas[0]?.id ?? '';
        this.cargarCandidatos();
      },
      error: e => (this.error = mensajeError(e))
    });
  }

  get lista() { return this.candidatos; }

  // Indica si el candidato aun puede cambiar de estado
  editable(c: FilaCandidato) { return ['Enviada', 'Preseleccionada', 'Entrevista'].includes(c.estado); }

  cambiarPlaza(id: string) { this.plazaId = id; this.cargarCandidatos(); }

  cargarCandidatos() {
    this.detalle = null;
    if (!this.plazaId) { this.candidatos = []; return; }
    // [API] Carga los candidatos de la plaza
    this.api.postulaciones(this.plazaId).subscribe({
      next: l => (this.candidatos = l.map(aFilaCandidato)),
      error: e => (this.error = mensajeError(e))
    });
  }
  porRechazar: FilaCandidato | null = null;

  // "Rechazada" pide confirmación; los demás estados se aplican directo
  elegirEstado(c: FilaCandidato, evento: Event) {
    const select = evento.target as HTMLSelectElement;
    if (select.value === 'Rechazada') {
      this.porRechazar = c;
      select.value = c.estado;   // vuelve al estado actual hasta que confirme
      return;
    }
    this.cambiarEstado(c, select.value);
  }

  cancelarRechazo() { this.porRechazar = null; }

  confirmarRechazo() {
    if (!this.porRechazar) return;
    const c = this.porRechazar;
    this.porRechazar = null;
    this.cambiarEstado(c, 'Rechazada');
  }
  verPerfil(c: FilaCandidato) { this.detalle = c; }

  cambiarEstado(c: FilaCandidato, estado: string) {
    this.error = '';
    // [API] Cambia el estado del candidato
    this.api.cambiarEstado(c.id, estado).subscribe({
      next: a => Object.assign(c, aFilaCandidato(a)),
      error: e => { this.error = mensajeError(e); this.cargarCandidatos(); }
    });
  }

  enviarOferta(c: FilaCandidato) {
    this.error = '';
    // [API] Envia la oferta al candidato
    this.api.enviarOferta(c.id).subscribe({
      next: a => {
        Object.assign(c, aFilaCandidato(a));
        this.mensaje = 'Oferta enviada a ' + c.estudiante + '. El estudiante recibirá una notificación.';
      },
      error: e => (this.error = mensajeError(e))
    });
  }

  descargar(c: FilaCandidato, tipo: 'resume' | 'cover-letter') {
    // [API] Descarga el documento del candidato
    this.api.documento(c.id, tipo).subscribe({
      next: blob => window.open(URL.createObjectURL(blob), '_blank'),
      error: e => (this.error = mensajeError(e))
    });
  }
}
