/** Öffnet den Druckdialog für eine fertige HTML-Seite, ohne neues Fenster und ohne Adresse. */
export function drucken(html: string): void {
  document.getElementById('druck')?.remove();
  const rahmen = document.createElement('iframe');
  rahmen.id = 'druck';
  rahmen.title = 'Druckansicht';
  rahmen.className = 'visually-hidden';
  // Ohne allow-scripts: Der Inhalt darf nichts ausführen.
  rahmen.setAttribute('sandbox', 'allow-same-origin allow-modals');
  rahmen.srcdoc = html;
  rahmen.onload = () => rahmen.contentWindow?.print();
  document.body.append(rahmen);
}
