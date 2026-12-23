import { DestroyRef, Signal, inject, signal } from '@angular/core';
import { StudioEtapa, StudioEtapaTipo, StudioFase } from '../../core/models/studio.model';

/** No celular (em pé ou deitado) o Studio mostra só o que serve até a gravação. */
export function usarCelular(): Signal<boolean> {
  const tela = window.matchMedia('(max-width: 767px), (max-height: 500px) and (pointer: coarse)');
  const celular = signal(tela.matches);
  const mudou = () => celular.set(tela.matches);
  tela.addEventListener('change', mudou);
  inject(DestroyRef).onDestroy(() => tela.removeEventListener('change', mudou));
  return celular.asReadonly();
}

/** Etapas até a gravação. Sem etapa de gravação no vídeo, valem as de planejamento. */
export function ateGravacao(etapas: StudioEtapa[]): StudioEtapa[] {
  const gravacao = etapas.find((e) => e.tipo === StudioEtapaTipo.Gravacao);
  return etapas.filter((e) => (gravacao ? e.ordem <= gravacao.ordem : e.fase === StudioFase.Planejamento));
}
