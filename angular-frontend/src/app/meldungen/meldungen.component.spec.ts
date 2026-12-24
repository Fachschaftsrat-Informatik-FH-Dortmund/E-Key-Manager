import { ComponentFixture, TestBed } from '@angular/core/testing';

import { MeldungenComponent } from './meldungen.component';
import { MeldungenService } from './meldungen.service';

describe('MeldungenComponent', () => {
  let fixture: ComponentFixture<MeldungenComponent>;
  let service: MeldungenService;

  beforeEach(() => {
    fixture = TestBed.createComponent(MeldungenComponent);
    service = TestBed.inject(MeldungenService);
  });

  const toasts = () => {
    fixture.detectChanges();
    return Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('ngb-toast'));
  };

  it('zeigt Titel und Text in der passenden Farbe', () => {
    service.fehler('Der E-Key ist gesperrt.', 'Ausleihe nicht möglich');

    const [toast] = toasts();
    expect(toast.textContent).toContain('Ausleihe nicht möglich');
    expect(toast.textContent).toContain('Der E-Key ist gesperrt.');
    expect(toast.classList).toContain('text-bg-danger');
  });

  it('schließt nur die angeklickte Meldung', () => {
    service.erfolg('eins');
    service.erfolg('zwei');

    toasts()[0].querySelector('button')!.click();

    expect(toasts().length).toBe(1);
    expect(toasts()[0].textContent).toContain('zwei');
  });
});
