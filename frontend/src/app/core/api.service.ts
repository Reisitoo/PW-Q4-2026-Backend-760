import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { UserDto } from './auth.service';

// [COMO FUNCIONA] Reune las llamadas al backend que usan las pantallas

// ===== Utilidades =====
// Convierte el estado del backend en texto legible
export const textoEstado = (s?: string | null): string =>
  ({ EnRevision: 'En revisión', EnCurso: 'En curso', Hibrida: 'Híbrida' } as Record<string, string>)[s ?? ''] ?? (s ?? '');
// Deja solo la fecha
export const soloFecha = (iso?: string | null): string => (iso ?? '').slice(0, 10);
// Ajusta la modalidad al formato del backend
export const modalidadApi = (m: string): string => (m === 'Híbrida' ? 'Hibrida' : m);

// ===== Datos que vienen del backend =====
export interface Plaza {
  id: string; companyId: string; companyName: string; title: string; career: string;
  totalSlots: number; filledSlots: number; availableSlots: number; isFull: boolean;
  modality: string; location: string; schedule: string; duration: string; functions: string;
  status: string; applicationsCount?: number | null;
}
export interface PlazaInput {
  title: string; career: string; totalSlots: number; modality: string;
  location: string; schedule: string; duration: string; functions: string;
}
export interface Postulacion {
  id: string; studentId: string; studentName: string; studentEmail?: string | null;
  studentCareer?: string | null; studentAccountNumber?: string | null;
  positionId: string; positionTitle: string; companyId: string; companyName: string;
  status: string; hasResume: boolean; hasCoverLetter: boolean; offerSentAt?: string | null; createdAt: string;
}
export interface Notificacion { id: string; type: string; title: string; message: string; isRead: boolean; createdAt: string; }
export interface Practica {
  id: string; applicationId: string; studentId: string; studentName: string; career?: string | null;
  positionId: string; positionTitle: string; companyId: string; companyName: string;
  requiredHours: number; validatedHours?: number | null; status: string;
  finalEvaluation?: string | null; finalScore?: number | null; hasCertificate: boolean;
}
export interface EntradaBitacora {
  id: string; internshipId: string; date: string; hours: number; description: string; status: string; reviewComment?: string | null;
}
export interface Progreso {
  internshipId: string; requiredHours: number; registeredHours: number; validatedHours: number;
  pendingHours: number; rejectedHours: number; remainingHours: number; percentValidated: number;
}
export interface EmpresaAdmin {
  id: string; name: string; description?: string | null; contactEmail: string; phone: string;
  address?: string | null; status: string; isActive: boolean;
}
export interface Usuario extends UserDto { createdAt: string; }
export interface Carrera { id: string; career: string; requiredHours: number; }

// ===== Datos listos para mostrar en pantalla =====
export interface FilaPlaza {
  id: string; puesto: string; empresa: string; carrera: string; cupos: number; ocupados: number;
  modalidad: string; ubicacion: string; horario: string; duracion: string; funciones: string;
  estado: string; postulaciones: number;
}
export const aFilaPlaza = (p: Plaza): FilaPlaza => ({
  id: p.id, puesto: p.title, empresa: p.companyName, carrera: p.career, cupos: p.totalSlots, ocupados: p.filledSlots,
  modalidad: textoEstado(p.modality), ubicacion: p.location, horario: p.schedule, duracion: p.duration,
  funciones: p.functions, estado: textoEstado(p.status), postulaciones: p.applicationsCount ?? 0});

export interface FilaBitacora { id: string; fecha: string; horas: number; descripcion: string; estado: string; comentario: string; }
export const aFilaBitacora = (e: EntradaBitacora): FilaBitacora => ({
  id: e.id, fecha: soloFecha(e.date), horas: e.hours, descripcion: e.description, estado: e.status, comentario: e.reviewComment ?? ''
});

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  private api = environment.apiUrl;   // [BACKEND] Direccion base de la API

  // Arma los parametros de la consulta
  private qs(o: Record<string, string | boolean | null | undefined>): HttpParams {
    let p = new HttpParams();
    for (const [k, v] of Object.entries(o)) if (v !== undefined && v !== null && v !== '') p = p.set(k, String(v));
    return p;
  }

  // ---------- Autenticacion ----------
  me() { return this.http.get<UserDto>(`${this.api}/auth/me`); }                                   // [API] Obtiene el usuario actual
  registrarEstudiante(d: { fullName: string; email: string; password: string; career: string; accountNumber: string }) {
    return this.http.post(`${this.api}/auth/register`, d);                                         // [API] Registra un estudiante
  }
  registrarEmpresa(d: { fullName: string; email: string; password: string; companyName: string; phone: string }) {
    return this.http.post(`${this.api}/auth/register-company`, d);                                 // [API] Registra una empresa
  }
  recuperar(email: string) { return this.http.post(`${this.api}/auth/forgot-password`, { email }); } // [API] Solicita recuperar la contrasena

  // ---------- Carreras ----------
  carreras() { return this.http.get<Carrera[]>(`${this.api}/requerimientos-carrera`); }            // [API] Obtiene las carreras
  guardarCarrera(career: string, requiredHours: number) {                                          // [API] Guarda las horas de una carrera ([ROLES] solo admin)
    return this.http.put<Carrera>(`${this.api}/requerimientos-carrera`, { career, requiredHours });
  }

  // ---------- Empresas ([ROLES] solo admin) ----------
  empresas() { return this.http.get<EmpresaAdmin[]>(`${this.api}/companies`); }                    // [API] Obtiene las empresas
  editarEmpresa(id: string, d: { name: string; contactEmail: string; phone: string; address: string; description: string }) {
    return this.http.put<EmpresaAdmin>(`${this.api}/companies/${id}`, d);                          // [API] Edita una empresa
  }
  aprobarEmpresa(id: string) { return this.http.put<EmpresaAdmin>(`${this.api}/companies/${id}/aprobar`, {}); }       // [API] Aprueba una empresa
  rechazarEmpresa(id: string) { return this.http.put<EmpresaAdmin>(`${this.api}/companies/${id}/rechazar`, {}); }     // [API] Rechaza una empresa
  desactivarEmpresa(id: string) { return this.http.put<EmpresaAdmin>(`${this.api}/companies/${id}/desactivar`, {}); } // [API] Desactiva una empresa
  activarEmpresa(id: string) { return this.http.put<EmpresaAdmin>(`${this.api}/companies/${id}/activar`, {}); }       // [API] Activa una empresa

  // ---------- Usuarios ([ROLES] solo admin) ----------
  estudiantes() { return this.http.get<Usuario[]>(`${this.api}/users`, { params: this.qs({ role: 'Estudiante' }) }); } // [API] Obtiene los estudiantes
  habilitar(id: string, career: string, accountNumber: string) {                                   // [API] Habilita a un estudiante
    return this.http.put<Usuario>(`${this.api}/users/${id}/enable`, { career, accountNumber, requirementsMet: true });
  }
  deshabilitar(id: string) { return this.http.put<Usuario>(`${this.api}/users/${id}/disable`, {}); } // [API] Desactiva a un estudiante

  // ---------- Plazas ----------
  plazas(f: { status?: string } = {}) { return this.http.get<Plaza[]>(`${this.api}/plazas`, { params: this.qs({ Status: f.status }) }); } // [API] Obtiene las plazas
  crearPlaza(d: PlazaInput) { return this.http.post<Plaza>(`${this.api}/plazas`, d); }                  // [API] Crea una plaza
  plaza(id: string) { return this.http.get<Plaza>(this.api + '/plazas/' + id); }
  editarPlaza(id: string, d: PlazaInput) { return this.http.put<Plaza>(this.api + '/plazas/' + id, d); }
  publicarPlaza(id: string) { return this.http.put<Plaza>(`${this.api}/plazas/${id}/publicar`, {}); }   // [API] Publica una plaza
  suspenderPlaza(id: string) { return this.http.put<Plaza>(`${this.api}/plazas/${id}/suspender`, {}); } // [API] Suspende una plaza
  cerrarPlaza(id: string) { return this.http.put<Plaza>(`${this.api}/plazas/${id}/cerrar`, {}); }       // [API] Cierra una plaza

  // ---------- Postulaciones ----------
  misPostulaciones() { return this.http.get<Postulacion[]>(`${this.api}/applications/mine`); }          // [API] Obtiene las postulaciones del estudiante
  postulaciones(positionId: string) {                                                                    // [API] Obtiene las postulaciones de una plaza
    return this.http.get<Postulacion[]>(`${this.api}/applications`, { params: this.qs({ positionId }) });
  }
  postular(positionId: string, resume: File, coverLetter?: File | null) {                                // [API] Envia una postulacion con sus documentos
    const fd = new FormData();
    fd.append('positionId', positionId);
    fd.append('resume', resume);
    if (coverLetter) fd.append('coverLetter', coverLetter);
    return this.http.post<Postulacion>(`${this.api}/applications`, fd);
  }
  cambiarEstado(id: string, status: string) {                                                            // [API] Cambia el estado de una postulacion
    return this.http.put<Postulacion>(`${this.api}/applications/${id}/status`, { status });
  }
  enviarOferta(id: string) { return this.http.post<Postulacion>(`${this.api}/applications/${id}/offer`, {}); } // [API] Envia una oferta al candidato
  documento(id: string, kind: 'resume' | 'cover-letter') {                                               // [API] Descarga un documento del candidato
    return this.http.get(`${this.api}/applications/${id}/documents/${kind}`, { responseType: 'blob' });
  }

  // ---------- Practicas ----------
  aceptarOferta(applicationId: string) { return this.http.post<Practica>(`${this.api}/internships/offers/${applicationId}/accept`, {}); }      // [API] Acepta una oferta
  rechazarOferta(applicationId: string) { return this.http.post<Postulacion>(`${this.api}/internships/offers/${applicationId}/decline`, {}); } // [API] Rechaza una oferta
  misPracticas() { return this.http.get<Practica[]>(`${this.api}/internships/mine`); }                   // [API] Obtiene las practicas del estudiante
  practicas(status?: string) { return this.http.get<Practica[]>(`${this.api}/internships`, { params: this.qs({ status }) }); } // [API] Obtiene las practicas
  evaluar(id: string, evaluation: string, score: number) {                                               // [API] Registra la evaluacion final
    return this.http.put<Practica>(`${this.api}/internships/${id}/evaluation`, { evaluation, score });
  }
  cerrarPractica(id: string) { return this.http.post<Practica>(`${this.api}/internships/${id}/close`, {}); } // [API] Cierra la practica y emite la constancia
  constancia(id: string) { return this.http.get(`${this.api}/internships/${id}/certificate`, { responseType: 'blob' }); } // [API] Descarga la constancia

  // ---------- Bitacora ----------
  bitacora(internshipId: string) { return this.http.get<EntradaBitacora[]>(`${this.api}/internships/${internshipId}/logbook`); }         // [API] Obtiene la bitacora
  progreso(internshipId: string) { return this.http.get<Progreso>(`${this.api}/internships/${internshipId}/logbook/progress`); }         // [API] Obtiene el progreso de horas
  crearEntrada(internshipId: string, d: { date: string; hours: number; description: string }) {                                          // [API] Registra una actividad
    return this.http.post<EntradaBitacora>(`${this.api}/internships/${internshipId}/logbook`, d);
  }
  validarEntrada(id: string) { return this.http.put<EntradaBitacora>(`${this.api}/logbook/${id}/validate`, {}); }                         // [API] Valida una actividad
  rechazarEntrada(id: string, comment: string) { return this.http.put<EntradaBitacora>(`${this.api}/logbook/${id}/reject`, { comment }); } // [API] Rechaza una actividad

  // ---------- Notificaciones ----------
  notificaciones() { return this.http.get<Notificacion[]>(`${this.api}/notifications`); }                // [API] Obtiene las notificaciones
  marcarTodasLeidas() { return this.http.put(`${this.api}/notifications/read-all`, {}); }                // [API] Marca las notificaciones como leidas
}
