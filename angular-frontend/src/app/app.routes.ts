import { Routes } from '@angular/router';

import { AnmeldenComponent } from './anmeldung/anmelden.component';
import { nurAbgemeldet, nurAngemeldet } from './anmeldung/anmeldung.guard';

export const routes: Routes = [
  { path: 'anmelden', component: AnmeldenComponent, canActivate: [nurAbgemeldet] },
  {
    path: '',
    // Schützt auch künftige Seiten, solange sie hier darunter stehen.
    canActivateChild: [nurAngemeldet],
    children: [
      { path: '', loadComponent: () => import('./dashboard/dashboard.component').then((m) => m.DashboardComponent) },
      { path: 'ausleihe', loadComponent: () => import('./ausleihe/ausleihe.component').then((m) => m.AusleiheComponent) },
      { path: 'ekey-list', loadComponent: () => import('./ekey-list/ekey-list.component').then((m) => m.EkeyListComponent) },
      { path: 'rueckgabe', loadComponent: () => import('./rueckgabe/rueckgabe.component').then((m) => m.RueckgabeComponent) },
      { path: 'rueckmeldung', loadComponent: () => import('./rueckmeldung/rueckmeldung.component').then((m) => m.RueckmeldungComponent) },
    ],
  },
  { path: '**', redirectTo: '' },
];
