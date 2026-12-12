import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth.service';
import { mensajeError } from '../../../core/http-error';

// [COMO FUNCIONA] Inicio de sesion
@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './login.component.html'
})
export class LoginComponent {
  private auth = inject(AuthService);
  private router = inject(Router);

  correo = '';
  clave = '';
  enviado = false;
  cargando = false;
  error = '';

  ingresar(formulario: any) {
    this.enviado = true;
    this.error = '';
    if (formulario.invalid) return;

    this.cargando = true;
    // [API] Inicia sesion
    this.auth.login(this.correo, this.clave).subscribe({
      next: () => {
        this.cargando = false;
        // [ROLES] Lleva al usuario a su panel
        this.router.navigate([this.auth.rol ? '/' + this.auth.rol : '/']);
      },
      error: err => {
        this.cargando = false;
        this.error = mensajeError(err);
      }
    });
  }
}