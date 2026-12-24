import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { AnmeldungService } from '../anmeldung/anmeldung.service';
import { Ich } from '../api/typen';
import { NavbarComponent } from './navbar.component';

describe('NavbarComponent', () => {
  const benutzer = signal<Ich | null>(null);

  async function navigation(url: string) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: '**', component: NavbarComponent }]),
        { provide: AnmeldungService, useValue: { benutzer } },
      ],
    });
    const harness = await RouterTestingHarness.create(url);
    await harness.fixture.whenStable();
    return harness.routeNativeElement!;
  }

  it('hebt die aktuelle Seite hervor', async () => {
    benutzer.set({ name: 'Theo Test', admin: false });
    const seite = await navigation('/ekeys/12345');

    expect(Array.from(seite.querySelectorAll('[aria-current=page]')).map((a) => a.textContent)).toEqual(['E-Keys']);
    expect(seite.textContent).not.toContain('Admin');
  });

  it('zeigt das Admin-Menü nur Admins', async () => {
    benutzer.set({ name: 'Ada Test', admin: true });

    expect((await navigation('/')).textContent).toContain('Admin');
  });

  it('bleibt ohne Anmeldung leer', async () => {
    benutzer.set(null);

    expect((await navigation('/')).querySelectorAll('.nav-link').length).toBe(0);
  });
});
