import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { DashboardComponent } from './dashboard.component';

it('Dashboard zählt den Bestand nach Zustand und Besitzer', () => {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  const fixture = TestBed.createComponent(DashboardComponent);
  fixture.detectChanges();
  const titel = () => Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('h2')).map((h) => h.textContent);
  expect(titel()[0]).toBe('Im Tresor: –');

  TestBed.inject(HttpTestingController).expectOne('/api/ekeys').flush([
    { besitzer: 'FSR', zustand: 'funktioniert' },
    { besitzer: 'FSR', zustand: 'funktioniert' },
    { besitzer: 'Student', zustand: 'funktioniert' },
    { besitzer: 'FSR', zustand: 'gesperrt' },
    { besitzer: 'verloren', zustand: 'gesperrt' },
  ]);
  fixture.detectChanges();

  expect(titel()).toEqual(['Im Tresor: 2', 'Ausgegeben: 1', 'Funktionierend: 3', 'Gesperrt im Tresor: 1']);
});
