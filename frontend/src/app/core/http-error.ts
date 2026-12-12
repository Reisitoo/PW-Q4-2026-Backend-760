import { HttpErrorResponse } from '@angular/common/http';

// Convierte un error del backend en un mensaje entendible
export function mensajeError(err: unknown): string {
  if (err instanceof HttpErrorResponse) {
    // Sin conexion con el servidor
    if (err.status === 0) return 'No se pudo conectar con el servidor. ¿Está corriendo el backend?';
    const body = err.error;
    if (body?.detail) return body.detail;
    if (body?.errors) return Object.values(body.errors as Record<string, string[]>).flat().join(' ');
    if (body?.title) return body.title;
  }
  return 'Ocurrió un error inesperado.';
}