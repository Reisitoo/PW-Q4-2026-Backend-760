import { Component, ElementRef, ViewChild, AfterViewInit } from '@angular/core';
import { RouterLink } from '@angular/router';

// [COMO FUNCIONA] Pagina de inicio
@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './landing.component.html'
})
export class LandingComponent implements AfterViewInit {
  @ViewChild('fondoVideo') fondoVideo!: ElementRef<HTMLVideoElement>;

  abierto: string | null = null;   // Perfil desplegado

  // [ROLES] Perfiles que se muestran
  perfiles = [
    { id: 'estudiantes', titulo: 'Estudiantes', img: 'assets/sombrero.png', emoji: '',
      info: 'Buscan plazas, postulan, aceptan ofertas y registran su bitácora.' },
    { id: 'empresas', titulo: 'Empresas', img: 'assets/edificio.png', emoji: '',
      info: 'Publican plazas, revisan postulaciones y validan horas.' },
    { id: 'coordinacion', titulo: 'Coordinación', img: '', emoji: '🛡️',
      info: 'Valida empresas y estudiantes, supervisa y consulta reportes en tiempo real.' }
  ];

  // Muestra u oculta la informacion del perfil
  alternar(id: string) {
    this.abierto = this.abierto === id ? null : id;
  }

  // Ajusta la velocidad del video de fondo
  ngAfterViewInit() {
    this.fondoVideo.nativeElement.playbackRate = 0.00001;
  }
}