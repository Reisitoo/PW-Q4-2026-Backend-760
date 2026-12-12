import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiService, modalidadApi, textoEstado } from '../../core/api.service';
import { mensajeError } from '../../core/http-error';

// [COMO FUNCIONA] Formulario para crear una plaza nueva o editar una existente
@Component({
  selector: 'app-nueva-plaza',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './nueva-plaza.component.html'
})
export class NuevaPlazaComponent implements OnInit {
  private api = inject(ApiService);
  private route = inject(ActivatedRoute);
  carreras: string[] = [];
  plaza = { puesto: '', carrera: '', cupos: 1, modalidad: '', ubicacion: '', horario: '', duracion: '', funciones: '' };
  // Si la direccion trae un id, el formulario edita esa plaza en lugar de crear una nueva
  editId: string | null = null;
  enviado = false;
  exito = false;
  cargando = false;
  error = '';

  constructor(private router: Router) {}

  ngOnInit() {
    // [API] Carga las carreras para elegir
    this.api.carreras().subscribe({ next: c => (this.carreras = c.map(x => x.career)), error: () => {} });

    this.editId = this.route.snapshot.queryParamMap.get('id');
    if (this.editId) {
      // [API] Carga los datos de la plaza que se va a editar
      this.api.plaza(this.editId).subscribe({
        next: p => (this.plaza = {
          puesto: p.title, carrera: p.career, cupos: p.totalSlots, modalidad: textoEstado(p.modality),
          ubicacion: p.location, horario: p.schedule, duracion: p.duration, funciones: p.functions
        }),
        error: e => (this.error = mensajeError(e))
      });
    }
  }

  enviar(formulario: any) {
    this.enviado = true;
    this.error = '';
    if (formulario.invalid) return;
    const p = this.plaza;
    this.cargando = true;
    const datos = {
      title: p.puesto, career: p.carrera, totalSlots: p.cupos, modality: modalidadApi(p.modalidad),
      location: p.ubicacion, schedule: p.horario, duration: p.duracion, functions: p.funciones
    };
    // [API] Guarda los cambios si se edita, o crea la plaza (queda en revision hasta que el admin la publique)
    const peticion = this.editId ? this.api.editarPlaza(this.editId, datos) : this.api.crearPlaza(datos);
    peticion.subscribe({
      next: () => { this.exito = true; setTimeout(() => this.router.navigate(['/empresa/plazas']), 1800); },
      error: e => { this.cargando = false; this.error = mensajeError(e); }
    });
  }
}
