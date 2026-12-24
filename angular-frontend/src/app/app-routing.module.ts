import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

import { AnmeldenComponent } from './anmeldung/anmelden.component';
import { nurAbgemeldet, nurAngemeldet } from './anmeldung/anmeldung.guard';
import { AusleiheComponent } from './ausleihe/ausleihe.component';
import { DashboardComponent } from './dashboard/dashboard.component';
import { EkeyListComponent } from './ekey-list/ekey-list.component';
import { RueckgabeComponent } from './rueckgabe/rueckgabe.component';
import { RueckmeldungComponent } from './rueckmeldung/rueckmeldung.component';

export const routes: Routes = [
  { path: 'anmelden', component: AnmeldenComponent, canActivate: [nurAbgemeldet] },
  {
    path: '',
    // Schützt auch künftige Seiten, solange sie hier darunter stehen.
    canActivateChild: [nurAngemeldet],
    children: [
      { path: '', component: DashboardComponent },
      { path: 'ausleihe', component: AusleiheComponent },
      { path: 'ekey-list', component: EkeyListComponent },
      { path: 'rückgabe', component: RueckgabeComponent },
      { path: 'rückmeldung', component: RueckmeldungComponent },
    ],
  },
  { path: '**', redirectTo: '' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}
