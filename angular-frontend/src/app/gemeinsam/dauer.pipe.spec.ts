import { DauerPipe } from './dauer.pipe';

it.each([
  ['2026-03-01T10:00:00Z', '2026-03-01T18:00:00Z', '0 Tage'],
  ['2026-03-01T10:00:00Z', '2026-03-02T10:00:00Z', '1 Tag'],
  ['2026-03-01T10:00:00Z', '2026-04-20T10:00:00Z', '50 Tage'],
  ['2026-03-10T10:00:00Z', '2026-06-09T10:00:00Z', '2 Monate'],
  ['2025-03-10T10:00:00Z', '2026-03-10T10:00:00Z', '1 Jahr'],
  ['2023-10-01T10:00:00Z', '2026-11-05T10:00:00Z', '3 Jahre, 1 Monat'],
  // Altdaten können ein Ende vor dem Beginn haben.
  ['2026-03-02T10:00:00Z', '2026-03-01T10:00:00Z', '0 Tage'],
])('Dauer von %s bis %s: %s', (beginn, ende, erwartet) => {
  expect(new DauerPipe().transform(beginn, ende)).toBe(erwartet);
});
