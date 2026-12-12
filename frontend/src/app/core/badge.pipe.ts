import { Pipe, PipeTransform } from '@angular/core';

// [COMO FUNCIONA] Asigna el color de cada estado
@Pipe({ name: 'badge', standalone: true })
export class BadgePipe implements PipeTransform {
  transform(estado: string): string {
    const e = (estado || '').toLowerCase();
    if (['aprobada', 'publicada', 'validada', 'habilitado', 'aceptada', 'seleccionada', 'en curso', 'finalizada', 'colocado'].includes(e)) return 'badge-ok';
    if (['pendiente', 'en revisión', 'preseleccionada', 'entrevista'].includes(e)) return 'badge-warn';
    if (['rechazada', 'desactivada', 'suspendida', 'cancelada', 'cerrada', 'no habilitado', 'declinada'].includes(e)) return 'badge-err';
    if (['enviada', 'sin colocar'].includes(e)) return 'badge-info';
    return 'badge-gray';
  }
}