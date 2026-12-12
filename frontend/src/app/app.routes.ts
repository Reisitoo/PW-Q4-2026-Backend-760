import { Routes } from '@angular/router';
import { ShellComponent } from './shared/shell/shell.component';
import { roleGuard } from './core/auth.guard';

// [COMO FUNCIONA] Define las pantallas y sus direcciones
export const routes: Routes = [
  // Rutas publicas
  { path: '', loadComponent: () => import('./pages/landing/landing.component').then(m => m.LandingComponent) },
  { path: 'login', loadComponent: () => import('./pages/auth/login/login.component').then(m => m.LoginComponent) },
  { path: 'registro', loadComponent: () => import('./pages/auth/registro/registro.component').then(m => m.RegistroComponent) },
  { path: 'recuperar', loadComponent: () => import('./pages/auth/recuperar/recuperar.component').then(m => m.RecuperarComponent) },

  // [ROLES] Panel del administrador
  {
    path: 'admin', component: ShellComponent, canActivate: [roleGuard], data: { role: 'admin' },
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard', loadComponent: () => import('./admin/dashboard/dashboard.component').then(m => m.AdminDashboardComponent) },
      { path: 'empresas', loadComponent: () => import('./admin/empresas/empresas.component').then(m => m.AdminEmpresasComponent) },
      { path: 'estudiantes', loadComponent: () => import('./admin/estudiantes/estudiantes.component').then(m => m.AdminEstudiantesComponent) },
      { path: 'plazas', loadComponent: () => import('./admin/plazas/plazas.component').then(m => m.AdminPlazasComponent) },
      { path: 'carreras', loadComponent: () => import('./admin/carreras/carreras.component').then(m => m.AdminCarrerasComponent) },
      { path: 'practicas', loadComponent: () => import('./admin/practicas/practicas.component').then(m => m.AdminPracticasComponent) }
    ]
  },
  // [ROLES] Panel de la empresa
  {
    path: 'empresa', component: ShellComponent, canActivate: [roleGuard], data: { role: 'empresa' },
    children: [
      { path: '', redirectTo: 'plazas', pathMatch: 'full' },
      { path: 'plazas', loadComponent: () => import('./empresa/plazas/plazas.component').then(m => m.EmpresaPlazasComponent) },
      { path: 'nueva-plaza', loadComponent: () => import('./empresa/nueva-plaza/nueva-plaza.component').then(m => m.NuevaPlazaComponent) },
      { path: 'postulaciones', loadComponent: () => import('./empresa/postulaciones/postulaciones.component').then(m => m.EmpresaPostulacionesComponent) },
      { path: 'bitacora', loadComponent: () => import('./empresa/bitacora/bitacora.component').then(m => m.EmpresaBitacoraComponent) }
    ]
  },
  // [ROLES] Panel del estudiante
  {
    path: 'estudiante', component: ShellComponent, canActivate: [roleGuard], data: { role: 'estudiante' },
    children: [
      { path: '', redirectTo: 'buscar', pathMatch: 'full' },
      { path: 'buscar', loadComponent: () => import('./estudiante/buscar/buscar.component').then(m => m.BuscarPlazasComponent) },
      { path: 'postulaciones', loadComponent: () => import('./estudiante/postulaciones/postulaciones.component').then(m => m.EstudiantePostulacionesComponent) },
      { path: 'practica', loadComponent: () => import('./estudiante/practica/practica.component').then(m => m.PracticaComponent) }
    ]
  },

  // Cualquier otra ruta vuelve al inicio
  { path: '**', redirectTo: '' }
];
