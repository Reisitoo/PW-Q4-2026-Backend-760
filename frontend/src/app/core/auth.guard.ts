import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

// [ROLES] Controla el acceso a los paneles segun el rol
export const roleGuard: CanActivateFn = (route) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  // Sin sesion, va al login
  if (!auth.estaAutenticado) return router.createUrlTree(['/login']);

  const requerido = route.data['role'];
  if (requerido && auth.rol !== requerido) {
    // Rol incorrecto, lo manda a su panel
    return router.createUrlTree([auth.rol ? '/' + auth.rol : '/login']);
  }
  return true;
};