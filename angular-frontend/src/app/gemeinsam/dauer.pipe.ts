import { Pipe, PipeTransform } from '@angular/core';

const TAG = 24 * 60 * 60 * 1000;

/** Leihdauer in Tagen, ab zwei Monaten in Monaten und Jahren. Ohne Ende bis heute. */
@Pipe({ name: 'dauer' })
export class DauerPipe implements PipeTransform {
  transform(beginn: string, ende: string | null): string {
    const von = new Date(beginn);
    const bis = ende ? new Date(ende) : new Date();
    const tage = Math.max(0, Math.floor((bis.getTime() - von.getTime()) / TAG));
    if (tage < 60) {
      return mehrzahl(tage, 'Tag', 'Tage');
    }
    const angebrochen = bis.getDate() < von.getDate() ? 1 : 0;
    const monate = (bis.getFullYear() - von.getFullYear()) * 12 + bis.getMonth() - von.getMonth() - angebrochen;
    const teile = [
      monate >= 12 ? mehrzahl(Math.floor(monate / 12), 'Jahr', 'Jahre') : '',
      monate % 12 > 0 ? mehrzahl(monate % 12, 'Monat', 'Monate') : '',
    ];
    return teile.filter(Boolean).join(', ');
  }
}

const mehrzahl = (zahl: number, eins: string, viele: string) => `${zahl} ${zahl === 1 ? eins : viele}`;
