import { NgOptimizedImage } from '@angular/common';
import { provideHttpClient, withInterceptors, withXhr } from '@angular/common/http';
import { NgModule, inject, provideAppInitializer } from '@angular/core';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { BrowserModule } from '@angular/platform-browser';
import { NgbModule } from '@ng-bootstrap/ng-bootstrap';
import { authInterceptor, provideAuth } from 'angular-auth-oidc-client';

import { AnmeldungService } from './anmeldung/anmeldung.service';
import { oidc } from './anmeldung/oidc';
import { sitzungInterceptor } from './anmeldung/sitzung.interceptor';
import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';
import { AusleiheComponent } from './ausleihe/ausleihe.component';
import { DashboardComponent } from './dashboard/dashboard.component';
import { CreateEkeyModalComponent } from './ekey-list/create-ekey-modal/create-ekey-modal.component';
import { EditEkeyModalComponent } from './ekey-list/edit-ekey-modal/edit-ekey-modal.component';
import { EkeyListComponent } from './ekey-list/ekey-list.component';
import { EntsperrEkeyModalComponent } from './ekey-list/entsperr-ekey-modal/entsperr-ekey-modal.component';
import { MeldungenComponent } from './meldungen/meldungen.component';
import { NavbarComponent } from './navbar/navbar.component';
import { RueckgabeComponent } from './rueckgabe/rueckgabe.component';
import { RueckmeldungComponent } from './rueckmeldung/rueckmeldung.component';

@NgModule({
  declarations: [
    AppComponent,
    NavbarComponent,
    AusleiheComponent,
    DashboardComponent,
    EkeyListComponent,
    CreateEkeyModalComponent,
    RueckgabeComponent,
    RueckmeldungComponent,
    EditEkeyModalComponent,
    EntsperrEkeyModalComponent,
  ],
  imports: [
    BrowserModule,
    AppRoutingModule,
    FormsModule,
    NgbModule,
    NgOptimizedImage,
    ReactiveFormsModule,
    MeldungenComponent,
  ],
  providers: [
    provideHttpClient(withXhr(), withInterceptors([authInterceptor(), sitzungInterceptor])),
    provideAuth({ config: oidc }),
    provideAppInitializer(() => inject(AnmeldungService).starten()),
  ],
  bootstrap: [AppComponent],
})
export class AppModule {}
