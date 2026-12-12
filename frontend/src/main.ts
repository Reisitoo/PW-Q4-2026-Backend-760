import { bootstrapApplication } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { AppComponent } from './app/app.component';
import { routes } from './app/app.routes';
import { authInterceptor } from './app/core/auth.interceptor';

// [COMO FUNCIONA] Arranca la aplicacion
bootstrapApplication(AppComponent, {
  providers: [
    provideRouter(routes),
    // [BACKEND] Habilita las peticiones al servidor
    provideHttpClient(withInterceptors([authInterceptor]))
  ]
}).catch(err => console.error(err));