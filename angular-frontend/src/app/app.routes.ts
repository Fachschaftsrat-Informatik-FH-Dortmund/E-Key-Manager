import { Routes } from '@angular/router';

import { AnmeldenComponent } from './anmeldung/anmelden.component';
import { nurAbgemeldet, nurAdmin, nurAngemeldet } from './anmeldung/anmeldung.guard';

export const routes: Routes = [
  { path: 'anmelden', component: AnmeldenComponent, canActivate: [nurAbgemeldet] },
  {
    path: '',
    // Schützt auch künftige Seiten, solange sie hier darunter stehen.
    canActivateChild: [nurAngemeldet],
    children: [
      { path: '', loadComponent: () => import('./dashboard/dashboard.component').then((m) => m.DashboardComponent) },
      { path: 'ausleihe', loadComponent: () => import('./ausleihe/ausleihe.component').then((m) => m.AusleiheComponent) },
      { path: 'ausleihen', loadComponent: () => import('./ausleihen/ausleihen.component').then((m) => m.AusleihenComponent) },
      { path: 'ekeys', loadComponent: () => import('./ekeys/ekeys.component').then((m) => m.EkeysComponent) },
      { path: 'ekeys/:ekeyId', loadComponent: () => import('./ekeys/ekey.component').then((m) => m.EkeyComponent) },
      { path: 'rueckgabe', loadComponent: () => import('./rueckgabe/rueckgabe.component').then((m) => m.RueckgabeComponent) },
      { path: 'rueckmeldung', canActivate: [nurAdmin], loadComponent: () => import('./rueckmeldung/rueckmeldung.component').then((m) => m.RueckmeldungComponent) },
    ],
  },
  { path: '**', redirectTo: '' },
];
