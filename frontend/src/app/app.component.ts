import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

// [COMO FUNCIONA] Componente principal que muestra la pantalla activa
@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet],
  template: '<router-outlet></router-outlet>'
})
export class AppComponent {}