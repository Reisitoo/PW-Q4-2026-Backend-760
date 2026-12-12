import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { mensajeError } from '../../../core/http-error';

// [COMO FUNCIONA] Recuperacion de contrasena
@Component({
  selector: 'app-recuperar',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './recuperar.component.html'
})
export class RecuperarComponent {
  private api = inject(ApiService);
  correo = '';
  enviado = false;
  exito = false;
  cargando = false;
  error = '';

  enviar(formulario: any) {
    this.enviado = true;
    this.error = '';
    if (formulario.invalid) return;
    this.cargando = true;
    // [API] Solicita el enlace de recuperacion
    this.api.recuperar(this.correo).subscribe({
      next: () => { this.exito = true; this.cargando = false; },
      error: e => { this.error = mensajeError(e); this.cargando = false; }
    });
  }
}