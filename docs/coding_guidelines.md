# Code-Richtlinien

Geltung: alle C#-Projekte der Lösung, soweit nicht anders angegeben. Diese Richtlinien werden durch Analyzer, `.editorconfig` und die Pipeline durchgesetzt, wo das möglich ist.

## 1. Sprache

- Quellcode, Bezeichner, Commit-Nachrichten: Englisch
- Dokumentation (docs/): Deutsch
- Benutzeroberfläche: Deutsch
- XML-Dokumentation und Kommentare im Code: Englisch

## 2. Benennung

Es gelten die C#-Namenskonventionen von Microsoft ("Identifier names"):

- PascalCase: Typen, Namespaces, öffentliche Member, Methoden, Konstanten
- camelCase: Parameter, lokale Variablen
- Interfaces beginnen mit `I`
- Private Instanzfelder beginnen mit `_`
- Keine Abkürzungen außer allgemein bekannten, keine Ein-Buchstaben-Namen (außer Schleifenzähler)
- Klarheit geht vor Kürze

## 3. Stil und Durchsetzung

- Ausgangspunkt der `.editorconfig` ist die Vorlage aus dem Repository dotnet/docs. Sie wird angepasst, Abweichungen werden in der Datei kommentiert.
- Die Microsoft-Seite "Common C# code conventions" dient als Referenz. Sie versteht sich als Beispiel zum Übernehmen oder Anpassen, nicht als verbindlicher Standard. Dokumentationsspezifische Vorgaben (z. B. Zeilenlänge) werden nicht übernommen.
- Nullable Reference Types sind in allen Projekten aktiviert.
- Analyzer: `AnalysisMode = Recommended`. Stilregeln (IDExxxx) werden im Build durchgesetzt (`EnforceCodeStyleInBuild = true`).
- Zusätzlich explizit aktiviert: CA1502 (zyklomatische Komplexität) und CA1505 (Wartbarkeitsindex), Schwellen in `CodeMetricsConfig.txt` als `AdditionalFiles`.
- Der Build läuft mit `-warnaserror`. Die Pipeline bricht bei jeder Warnung ab.
- Spezifische Ausnahmetypen verwenden, kein Fangen von `Exception` ohne Grund. `async`/`await` für I/O-gebundene Arbeit.

## 4. Architektur (Prinzip)

- Clean Architecture, Abhängigkeiten zeigen nur nach innen.
- Fachregeln liegen in Domain und Application, nicht in der Oberfläche und nicht in der Infrastruktur.
- Razor-Page-Modelle sind dünn und delegieren an die Anwendungsschicht.
- Die konkrete Struktur steht in docs/architecture.md.

## 5. Dokumentation im Code

- Alle öffentlichen Member der Produktionsprojekte erhalten XML-Dokumentation. Testprojekte sind ausgenommen.
- Zusätzliche Kommentare nur dort, wo die Absicht nicht aus dem Code folgt (das Warum, nicht das Was).

## 6. Tests

- Framework: xUnit
- Namensschema: `Methode_Szenario_Erwartung` (englisch), z. B. `Assign_PersonOnLeave_ReturnsViolation`
- Aufbau Arrange, Act, Assert, ein fachlicher Gegenstand je Test
- Tests prüfen Verhalten, nicht Implementierungsdetails, und sind deterministisch
- Die Testprojekte spiegeln die Struktur der Produktionsprojekte
- Neue Tests dürfen jederzeit ergänzt werden. Bestehende Tests werden nur nach ausdrücklicher Freigabe geändert oder gelöscht.

## 7. Frontend

- Razor Pages mit serverseitigem Rendering
- Tailwind CSS mit DaisyUI, Build über die Tailwind-CLI, keine weitere JavaScript-Build-Kette
- AlpineJS nur für Interaktion, inline und minimal. Kein eigener JavaScript-Code, der über Alpine hinausgeht, ohne Freigabe.
- Keine Inline-Stile, Gestaltung ausschließlich über Tailwind- und DaisyUI-Klassen
- Das Frontend wird funktional geprüft. Komplexität, Coverage und Analyzer-Kennzahlen gelten nur für C#.

## 8. Qualitätsvorgaben (Definition of Done)

| Kennzahl | Schwelle |
|---|---|
| Build | ohne Fehler und ohne Warnungen |
| Analyzer-Warnungen (Regelsatz Recommended plus Stil, CA1502, CA1505) | 0 |
| Zyklomatische Komplexität je Methode (CA1502) | höchstens 25 |
| Wartbarkeitsindex (CA1505) | mindestens 20 |
| Zeilenabdeckung Domain und Application | mindestens 80 % |
| Tests | alle grün |

## 9. Versionsverwaltung

- Ein Commit je abgeschlossenem Task.
- Commit-Nachricht: `<Task-ID>: <Kurzbeschreibung>` (englisch).