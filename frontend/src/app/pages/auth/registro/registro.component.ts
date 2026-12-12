import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { mensajeError } from '../../../core/http-error';

// [COMO FUNCIONA] Registro de estudiantes y empresas
@Component({
  selector: 'app-registro',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './registro.component.html'
})
export class RegistroComponent implements OnInit {
  private api = inject(ApiService);
  carreras: string[] = [];
  tipo: 'estudiante' | 'empresa' = 'estudiante';   // [ROLES] Tipo de cuenta
  datos = { nombre: '', cuenta: '', carrera: '', empresa: '', telefono: '', correo: '', clave: '', confirmar: '' };
  enviado = false;
  exito = false;
  cargando = false;
  error = '';

  constructor(private router: Router) {}

  ngOnInit() {
    // [API] Carga las carreras para elegir
    this.api.carreras().subscribe({ next: c => (this.carreras = c.map(x => x.career)), error: () => {} });
  }

  get clavesIguales() { return this.datos.clave === this.datos.confirmar; }

  registrar(formulario: any) {
    this.enviado = true;
    this.error = '';
    if (formulario.invalid || !this.clavesIguales) return;
    this.cargando = true;
    const d = this.datos;
    // [API] Registra al estudiante o a la empresa
    const peticion = this.tipo === 'estudiante'
      ? this.api.registrarEstudiante({ fullName: d.nombre, email: d.correo, password: d.clave, career: d.carrera, accountNumber: d.cuenta })
      : this.api.registrarEmpresa({ fullName: d.nombre, email: d.correo, password: d.clave, companyName: d.empresa, phone: d.telefono });
    peticion.subscribe({
      next: () => { this.exito = true; setTimeout(() => this.router.navigate(['/login']), 1800); },
      error: e => { this.cargando = false; this.error = mensajeError(e); }
    });
  }
}