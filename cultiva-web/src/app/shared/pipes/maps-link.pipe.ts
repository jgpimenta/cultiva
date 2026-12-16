import { Pipe, PipeTransform } from '@angular/core';

/**
 * Link de busca do Google Maps para um endereço.
 * Partes extras (cidade, país) só entram se o endereço ainda não as contém,
 * para que "Rua X, 10" vire "Rua X, 10, Lisboa, Portugal".
 */
export function linkGoogleMaps(endereco?: string | null, ...contexto: (string | null | undefined)[]): string | null {
  const texto = (endereco ?? '').trim();
  if (!texto) return null;
  const minusculo = texto.toLowerCase();
  const extras = contexto
    .map((c) => (c ?? '').trim())
    .filter((c) => c && !minusculo.includes(c.toLowerCase()));
  const busca = [texto, ...extras].join(', ');
  return `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(busca)}`;
}

/** Uso: <a [href]="endereco | mapsLink: cidade : pais" target="_blank" rel="noopener">. */
@Pipe({ name: 'mapsLink', standalone: true })
export class MapsLinkPipe implements PipeTransform {
  transform(endereco?: string | null, ...contexto: (string | null | undefined)[]): string | null {
    return linkGoogleMaps(endereco, ...contexto);
  }
}
