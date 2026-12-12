import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { ApiService } from '../../core/api.service';

type Rol = 'admin' | 'empresa' | 'estudiante';

// [ROLES] Opciones del menu de cada rol
const MENUS: Record<Rol, { ruta: string; texto: string; icono: string }[]> = {
  admin: [
    { ruta: '/admin/dashboard', texto: 'Dashboard', icono: '📊' },
    { ruta: '/admin/empresas', texto: 'Empresas', icono: '🏢' },
    { ruta: '/admin/estudiantes', texto: 'Estudiantes', icono: '🎓' },
    { ruta: '/admin/plazas', texto: 'Plazas', icono: '📌' },
    { ruta: '/admin/carreras', texto: 'Horas por carrera', icono: '⏱️' },
    { ruta: '/admin/practicas', texto: 'Prácticas', icono: '🎯' }
  ],
  empresa: [
    { ruta: '/empresa/plazas', texto: 'Mis plazas', icono: '📌' },
    { ruta: '/empresa/nueva-plaza', texto: 'Nueva plaza', icono: '➕' },
    { ruta: '/empresa/postulaciones', texto: 'Postulaciones', icono: '📥' },
    { ruta: '/empresa/bitacora', texto: 'Bitácora y horas', icono: '📝' }
  ],
  estudiante: [
    { ruta: '/estudiante/buscar', texto: 'Buscar plazas', icono: '🔎' },
    { ruta: '/estudiante/postulaciones', texto: 'Mis postulaciones', icono: '📄' },
    { ruta: '/estudiante/practica', texto: 'Mi práctica', icono: '⏳' }
  ]
};
const NOMBRES: Record<Rol, string> = { admin: 'Administrador', empresa: 'Empresa', estudiante: 'Estudiante' };

// [COMO FUNCIONA] Estructura comun de los paneles: menu, barra superior y contenido
@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './shell.component.html'
})
export class ShellComponent implements OnInit {
  private api = inject(ApiService);
  rol: Rol;
  menu;
  menuAbierto = false;
  notifAbierto = false;
  notificaciones: { texto: string; fecha: string; leida: boolean }[] = [];

  auth: AuthService;

  constructor(route: ActivatedRoute, auth: AuthService) {
    this.auth = auth;
    this.rol = route.snapshot.data['role'];   // [ROLES] Rol del panel actual
    this.menu = MENUS[this.rol];
  }

  ngOnInit() {
    // [ROLES] Solo el estudiante recibe notificaciones
    if (this.rol !== 'estudiante') return;
    // [API] Carga las notificaciones
    this.api.notificaciones().subscribe({
      next: l => (this.notificaciones = l.map(n => ({
        texto: n.message, fecha: new Date(n.createdAt).toLocaleString('es-HN'), leida: n.isRead
      }))),
      error: () => {}
    });
  }

  alternarNotif() { this.notifAbierto = !this.notifAbierto; }

  marcarLeidas() {
    // [API] Marca las notificaciones como leidas
    this.api.marcarTodasLeidas().subscribe({ next: () => this.notificaciones.forEach(n => (n.leida = true)) });
  }

  get rolTexto() { return NOMBRES[this.rol]; }
  get nombre() { return this.auth.user()?.fullName ?? this.rolTexto; }
  get inicial() {
    const u = this.auth.user();
    return (u?.email || u?.fullName || this.rolTexto).trim().charAt(0).toUpperCase();
  }
  cerrarSesion() { this.auth.logout(); }
  get sinLeer() { return this.notificaciones.filter(n => !n.leida).length; }
}
