import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { BadgePipe } from '../../core/badge.pipe';
import { ApiService, EmpresaAdmin } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

interface FilaEmpresa {
  id: string; nombre: string; correo: string; telefono: string; direccion: string; descripcion: string; estado: string;
}

// [COMO FUNCIONA] Aprueba, rechaza, edita y desactiva empresas
@Component({
  selector: 'app-admin-empresas',
  standalone: true,
  imports: [CommonModule, FormsModule, BadgePipe],
  templateUrl: './empresas.component.html'
})
export class AdminEmpresasComponent implements OnInit {
  private api = inject(ApiService);
  empresas: FilaEmpresa[] = [];
  filtro = '';
  editando: FilaEmpresa | null = null;
  error = '';

  ngOnInit() {
    // [API] Carga las empresas
    this.api.empresas().subscribe({
      next: l => (this.empresas = l.map(c => this.aFila(c))),
      error: e => (this.error = mensajeError(e))
    });
  }

  get filtradas() { return this.empresas.filter(e => !this.filtro || e.estado === this.filtro); }

  // Prepara los datos de la empresa para la tabla
  private aFila(c: EmpresaAdmin): FilaEmpresa {
    return {
      id: c.id, nombre: c.name, correo: c.contactEmail, telefono: c.phone,
      direccion: c.address ?? '', descripcion: c.description ?? '',
      estado: !c.isActive ? 'Desactivada' : c.status
    };
  }
  // Actualiza la fila con los datos nuevos
  private reemplazar(c: EmpresaAdmin) {
    const i = this.empresas.findIndex(x => x.id === c.id);
    if (i >= 0) this.empresas[i] = this.aFila(c);
  }
  private ejecutar(obs: Observable<EmpresaAdmin>) {
    this.error = '';
    obs.subscribe({ next: c => this.reemplazar(c), error: e => (this.error = mensajeError(e)) });
  }

  aprobar(e: FilaEmpresa) { this.ejecutar(this.api.aprobarEmpresa(e.id)); }       // [API] Aprueba la empresa
  rechazar(e: FilaEmpresa) { this.ejecutar(this.api.rechazarEmpresa(e.id)); }     // [API] Rechaza la empresa
  desactivar(e: FilaEmpresa) { this.ejecutar(this.api.desactivarEmpresa(e.id)); } // [API] Desactiva la empresa (no se elimina)
  activar(e: FilaEmpresa) { this.ejecutar(this.api.activarEmpresa(e.id)); }       // [API] Activa la empresa
  editar(e: FilaEmpresa) { this.editando = { ...e }; }

  guardar() {
    if (!this.editando) return;
    const e = this.editando;
    this.error = '';
    // [API] Guarda los cambios de la empresa
    this.api.editarEmpresa(e.id, {
      name: e.nombre, contactEmail: e.correo, phone: e.telefono, address: e.direccion, description: e.descripcion
    }).subscribe({
      next: c => { this.reemplazar(c); this.editando = null; },
      error: err => (this.error = mensajeError(err))
    });
  }
}