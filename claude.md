# Dienstplantool

ASP.NET Core mit Razor Pages, Clean Architecture, EF Core mit SQLite.

## Maßgebliche Dokumente

- Anforderungen: docs/product_specs.md (nicht ändern)
- Code-Richtlinien und Qualitätsvorgaben: docs/coding_guidelines.md
- Weitere Dokumente unter docs/ gelten, sofern vorhanden.

## Arbeitsweise

- Bearbeite nur den im Auftrag genannten Task, nichts darüber hinaus.
- Triff keine Annahmen. Bei Lücken, Widersprüchen oder Mehrdeutigkeiten in der
  Vorgabe oder im Auftrag: stoppe, stelle eine konkrete Rückfrage und warte auf
  die Antwort, bevor du weiterarbeitest.
- Neue NuGet- oder npm-Pakete nur nach ausdrücklicher Freigabe. Schlage das
  Paket vor, begründe es und warte.
- Keine Subagenten und keine parallelen Agenten verwenden.
- Arbeite nur innerhalb dieses Repositories.
- Die Konfiguration der Qualitätswerkzeuge (.editorconfig, CodeMetricsConfig.txt,
  Directory.Build.props) nicht ändern.
- Schlage nach Abschluss eines Tasks einen Commit vor (Nachricht und betroffene
  Dateien). Führe Commits und Pushes nur nach ausdrücklicher Freigabe aus.
- Die Commit-Nachricht beginnt mit der Task-ID.

## Architektur

- Clean Architecture, Abhängigkeiten zeigen nur nach innen.
- Die konkrete Struktur wird in docs/architecture.md festgelegt und dort gepflegt.
- Projektparameter (Mindestruhezeit, maximale Tagesarbeitszeit) stehen in der
  Konfiguration, nicht im Code.

## Tests

- Neue Tests dürfen jederzeit ergänzt werden.
- Bestehende Tests nur nach ausdrücklicher Freigabe ändern oder löschen:
  Änderung vorschlagen, begründen und auf Freigabe warten.
- Tests prüfen Verhalten, nicht Implementierungsdetails.
- Nach Änderungen die Tests ausführen.

## Sprache

- Dokumentation: Deutsch
- Quellcode, Bezeichner, Commit-Nachrichten: Englisch
- Benutzeroberfläche: Deutsch