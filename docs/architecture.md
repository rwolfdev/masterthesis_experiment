# Architektur: Dienstplantool

Quellen: `docs/product_specs.md` (Vorgabe), `docs/requirements.md` (Stories, Klärungen K-x, abgeleitete Festlegungen A-x), `docs/coding_guidelines.md`.
Dieses Dokument legt die konkrete Struktur der Lösung fest (Task T-1-1). Es wird bei Architekturänderungen fortgeschrieben.

---

## 1. Entscheidungen aus Rückfragen (26.11.2026)

| ID | Entscheidung |
|---|---|
| R-1 | Der Freigabestatus wird gespeichert. Verliert ein Plan die Freigabe (K-9), bleibt er „Nicht freigegeben“, auch wenn der Verstoß später behoben wird. Nur eine erneute manuelle Freigabe setzt den Status wieder. |
| R-2 | Mindestruhezeit und maximale Tagesarbeitszeit werden beim Start aus der Konfiguration gelesen. Eine Änderung wirkt nach einem Neustart. Beim Start werden alle freigegebenen Pläne neu geprüft und verlieren bei Verstößen den Freigabestatus. |
| R-3 | Zielplattform ist .NET 10 (LTS) mit EF Core 10. |
| R-4 | Die Oberfläche wird mit Integrationstests über `WebApplicationFactory` getestet. Das Paket `Microsoft.AspNetCore.Mvc.Testing` wird dafür benötigt; die Paketfreigabe erfolgt mit T-1-2 (siehe Abschnitt 10). |
| R-5 | Alle Entitäten haben eine `Id` vom Typ `Guid`. Die Id wird in der Domäne beim Anlegen erzeugt (Factory-Methode), unabhängig von der Datenbank. Der Rufdienst-Seed verwendet einen festen `Guid`. |
| R-6 | Zur Eindeutigkeit von Namen (A-7, AN-3) legt die Domäne den Namensvergleich (getrimmt, ohne Unterscheidung von Groß- und Kleinschreibung) und den Fehlercode fest. Die Prüfung gegen den Bestand erfolgt im Application-Service (Abschnitt 5). |
| R-7 | Listen nach Namen (z. B. Qualifikationen) werden im Application-Service nach Namen sortiert: ohne Unterscheidung von Groß- und Kleinschreibung und linguistisch, unabhängig von der Serverkultur (`StringComparer.InvariantCultureIgnoreCase`), sodass Umlaute beim Grundbuchstaben stehen. |
| R-8 | Das „Domänenmodell Wochenplan“ in T-5-1 umfasst das Wertobjekt `IsoWeek` und die Entität `Assignment`. Die Entität `WeekPlan` mit Freigabestatus und ihre Tabelle entstehen vollständig mit T-15-1 (Entscheidung vom 26.11.2026). |
| R-9 | Der Anwendungsfall „Prüfergebnis einer Woche ermitteln“ (T-8-2) ist ein eigener Service `WeekCheckService` in `Application/Scheduling`. `WeekScheduleService.GetWeekAsync` sowie später `ApprovalService` und `ApprovalRevalidator` verwenden ihn (Entscheidung vom 26.11.2026). |
| R-10 | Regel 2 gilt wörtlich: Auch zwischen Arbeitsschichten am selben Tag und zwischen direkt aneinander anschließenden Schichten (Abstand 0 h, z. B. 06–10 und 10–14) ist ein Abstand unter der Mindestruhezeit ein Verstoß (Entscheidung vom 26.11.2026). |
| R-11 | Bei Regel 2 wird die Ruhezeit nach jeder Arbeitsschicht bis zur nächsten, nicht überschneidenden Arbeitsschicht derselben Person gemessen (Folgeschicht), nicht zwischen allen Paaren (Entscheidung vom 26.11.2026). |
| R-12 | Die Ist-Zahl der Unterbesetzung zählt verschiedene Personen. Ist dieselbe Person derselben Schicht am selben Tag zweimal zugewiesen, zählt sie einmal (Entscheidung vom 26.11.2026). |
| R-13 | Der `StaffingAnalyzer` ist eine eigenständige, statische Funktion und wird nicht vom `ScheduleChecker` aufgerufen. `WeekCheckService` ruft beide auf und fasst Verstöße und Unterbesetzungen zu einem `CheckResult` zusammen (Entscheidung vom 26.11.2026). |
| R-14 | Die Neubewertung der Freigaben läuft nach dem Speichern der Änderung, weil die Abfragen der Regelprüfung neue und gelöschte Datensätze erst danach sehen. `ApprovalRevalidator.SaveChangesAndRevalidateAsync` speichert die Änderung, bewertet alle freigegebenen Pläne neu und speichert entzogene Freigaben; alles läuft in einer Transaktion (`IUnitOfWork.ExecuteInTransactionAsync`). Ein zweites Speichern erfolgt nur, wenn eine Freigabe entzogen wurde (Entscheidung vom 26.11.2026). |

### 1.1 Entscheidungen zum Change Request „Mindestbesetzung je Qualifikation“ (27.11.2026)

Grundlage: `docs/requirements.md` Abschnitt 6 (CR-1 bis CR-9, US-16 bis US-18).

| ID | Entscheidung |
|---|---|
| R-15 | Qualifikationsanforderungen sind Wertobjekte `QualificationRequirement` (`QualificationId`, `MinimumCount`) im `ShiftType`. Sie werden wie die Qualifikationen der Mitarbeitenden als Eigentum (`OwnsMany`) in einer eigenen Tabelle gespeichert. Die Domäne prüft Mindestanzahl, Obergrenze und Eindeutigkeit (CR-1, CR-2, CR-5), der Application-Service prüft, ob die Qualifikation im Katalog existiert (analog `EmployeeService`). |
| R-16 | Fehlende Qualifikationen ermittelt der statische `QualificationAnalyzer` als eigene, reine Funktion neben `StaffingAnalyzer` (analog R-13). Sie sind weder Verstoß noch Unterbesetzung, sondern eine dritte Befundart `QualificationShortfall` in `CheckResult`. |
| R-17 | Die Einstellung „Unterbesetzung einer Qualifikation erlauben“ ist die Eigenschaft `AllowsQualificationShortfall` von `WeekPlan`. Ein Plan-Datensatz entsteht bei der ersten Freigabe oder beim ersten Setzen der Einstellung. Der Anwendungsfall zum Setzen liegt in `WeekScheduleService`, weil dieser Service die Anwendungsfälle der Wochenansicht bündelt und Plan-Repository sowie Neubewertung bereits kennt. |
| R-18 | Die Freigabebedingung steht vollständig in `WeekPlan`: keine Verstöße und – sofern die Einstellung nicht gesetzt ist – keine fehlenden Qualifikationen. Bei beidem gilt der Fehler für Verstöße. Die Neubewertung (R-14, E-6) bleibt unverändert und deckt damit auch das Abwählen der Einstellung ab (CR-8). |
| R-19 | Weil Qualifikationen der Mitarbeitenden und Anforderungen der Schichttypen das Prüfergebnis beeinflussen, lösen auch das Ändern von Mitarbeitenden und das Anlegen von Schichttypen die Neubewertung aus. Ein neuer Schichttyp mit Anforderungen hat an jedem Tag fehlende Qualifikationen. Wie bei A-9 betrifft das alle freigegebenen Pläne, auch vergangene Wochen (E-6). |
| R-20 | Bestehende öffentliche Signaturen bleiben erhalten, wo das ohne Doppellogik möglich ist: `ShiftType.CreateWork`/`Update` und `ShiftTypeService.CreateAsync`/`UpdateAsync` erhalten Überladungen mit Anforderungen; die bisherigen Varianten legen keine Anforderungen an bzw. lassen sie unverändert. `CheckResult` erhält einen zusätzlichen Konstruktor. |

---

## 2. Schichten und Abhängigkeiten

```
            ┌───────────────────────────────┐
            │  Web (Razor Pages, Composition │
            │  Root, Konfiguration)          │
            └──────┬─────────────────┬──────┘
                   │                 │ (nur DI-Registrierung)
                   ▼                 ▼
            ┌─────────────┐   ┌────────────────┐
            │ Application │◄──│ Infrastructure │
            └──────┬──────┘   └───────┬────────┘
                   ▼                  │
            ┌─────────────┐           │
            │   Domain    │◄──────────┘
            └─────────────┘
```

| Schicht | Inhalt | Darf referenzieren |
|---|---|---|
| Domain | Entitäten, Wertobjekte, Fachregeln (Regelprüfung, Unterbesetzung, Freigabebedingung), `Result` | nichts (nur BCL) |
| Application | Anwendungsfälle (Services), DTOs, Schnittstellen für Persistenz (`I…Repository`, `IUnitOfWork`), Neubewertung der Freigaben | Domain |
| Infrastructure | EF Core `DbContext`, Entity-Konfigurationen, Migrationen, Repository-Implementierungen, DI-Erweiterung `AddInfrastructure` | Application, Domain |
| Web | Razor Pages und PageModels, Layout, Tailwind/DaisyUI/AlpineJS, deutsche Anzeigetexte, `Program.cs` (Composition Root), Konfigurationsbindung | Application, Infrastructure (nur in `Program.cs` für DI und Migration), Domain (nur für Enums/Wertobjekte, die DTOs transportieren) |

Regeln:

- Abhängigkeiten zeigen nur nach innen. Domain und Application kennen weder EF Core noch ASP.NET Core.
- Fachregeln liegen ausschließlich in Domain (Regeln, Invarianten) und Application (Ablauf, Eindeutigkeitsprüfungen gegen den Bestand). PageModels sind dünn: Eingabe binden, Service aufrufen, Ergebnis abbilden, umleiten.
- PageModels verwenden ausschließlich Application-Services und deren DTOs, keine Repositories und keinen `DbContext`.

Durchsetzung: über Projektreferenzen. Zusätzlich gibt es reflexionsbasierte Architekturtests, die `Assembly.GetReferencedAssemblies()` prüfen (Domain referenziert keine Lösungsprojekte; Application referenziert weder Infrastructure noch Web noch EF Core). Dafür ist kein zusätzliches Paket nötig.

---

## 3. Projektstruktur

Bezeichner im Code sind englisch; der Produktname im Code lautet daher `DutyRoster`.

```
DutyRoster.slnx
Directory.Build.props            (bestehend, unverändert)
.editorconfig, CodeMetricsConfig.txt (bestehend, unverändert)
src/
  DutyRoster.Domain/
    Common/            Result, DomainError
    Qualifications/    Qualification
    Employees/         Employee, EmployeeQualification
    ShiftTypes/        ShiftType, ShiftKind, QualificationRequirement
    Absences/          Absence, AbsenceKind
    Scheduling/        Assignment, WeekPlan, IsoWeek, TimePeriod
    Rules/             IScheduleRule, RuleKind, Violation, RuleParameters,
                       ScheduleContext, ScheduledShift, ScheduleChecker,
                       DoubleBookingRule, MinimumRestRule, MaximumDailyWorkingTimeRule,
                       AbsenceRule, OnCallCoverageRule,
                       StaffingAnalyzer, StaffingShortfall,
                       QualificationAnalyzer, QualificationShortfall, CheckResult
  DutyRoster.Application/
    Abstractions/      IQualificationRepository, IEmployeeRepository, IShiftTypeRepository,
                       IAbsenceRepository, IAssignmentRepository, IWeekPlanRepository, IUnitOfWork
    Qualifications/    QualificationService + DTOs
    Employees/         EmployeeService + DTOs
    ShiftTypes/        ShiftTypeService + DTOs
    Absences/          AbsenceService + DTOs
    Scheduling/        WeekScheduleService (Woche laden, zuweisen, entfernen, Rufdienst) + DTOs,
                       WeekCheckService (Prüfergebnis einer Woche)
    Approval/          ApprovalService (freigeben), ApprovalRevalidator (Neubewertung)
    DependencyInjection.cs  (AddApplication)
  DutyRoster.Infrastructure/
    Persistence/       DutyRosterDbContext, Configurations/, Repositories/, Migrations/
    DependencyInjection.cs  (AddInfrastructure)
  DutyRoster.Web/
    Pages/             siehe Abschnitt 7
    Display/           deutsche Texte für Regeln, Fehlercodes, Abwesenheitsarten
    Styles/            Tailwind-Eingabedatei
    wwwroot/           erzeugtes CSS, AlpineJS
    Program.cs, appsettings.json
    SchedulingConfiguration.cs  (liest und validiert den Abschnitt Scheduling, siehe Abschnitt 8)
tests/
  DutyRoster.Domain.Tests/
  DutyRoster.Application.Tests/
  DutyRoster.Infrastructure.Tests/
  DutyRoster.Web.Tests/
```

Die Testprojekte spiegeln die Ordnerstruktur der Produktionsprojekte.

---

## 4. Domänenmodell

### 4.1 Entitäten

| Typ | Eigenschaften | Invarianten / Verhalten |
|---|---|---|
| `Qualification` | `Id`, `Name` | Name Pflicht (getrimmt). `Rename`. Kein Löschen (K-10). |
| `Employee` | `Id`, `Name`, `QualificationIds` | Name Pflicht. `Rename`, `SetQualifications` (doppelte Ids werden ignoriert). Kein Löschen (K-10). Keine Qualifikationsprüfung bei Zuweisungen (K-4). Die Zuordnung wird intern als Wertobjekt `EmployeeQualification` (`QualificationId`) gehalten, damit sie ohne Navigationseigenschaft in der Tabelle `EmployeeQualifications` gespeichert werden kann. |
| `ShiftType` | `Id`, `Name`, `Kind` (`Work`/`OnCall`), `Start`, `End` (`TimeOnly?`), `RequiredStaff` (`int?`) | Für `Work`: Start und End Pflicht und verschieden, `RequiredStaff ≥ 1` (A-7). `CrossesMidnight` (End ≤ Start, K-2), `Duration`, `GetPeriod(DateOnly)` → `TimePeriod`. Für `OnCall`: keine Uhrzeiten, kein Bedarf, ganztägig. Kein Löschen. |
| `ShiftType` – Ergänzung CR (R-15) | `QualificationRequirements` | Nur für `Work`. Je Qualifikation höchstens eine Anforderung (CR-1); `MinimumCount ≥ 1` und `≤ RequiredStaff` (CR-2), auch wenn nur `RequiredStaff` geändert wird. Für `OnCall` keine Anforderungen (CR-5). `Employee` bleibt unverändert: Zuweisungen werden weiterhin nicht verhindert (K-4, Abschnitt 6.1 der Anforderungen). |
| `Absence` | `Id`, `EmployeeId`, `From`, `To` (`DateOnly`), `Kind` (`Vacation`, `Sickness`, `Other`) | `To ≥ From` (A-7). `Covers(DateOnly)` schließt beide Grenzen ein (US-13 AK 5). Ändern und Löschen erlaubt (K-8). |
| `Assignment` | `Id`, `EmployeeId`, `ShiftTypeId`, `Date` (`DateOnly`) | `Date` ist der Kalendertag des Schichtbeginns (K-2). Mehrfache und regelwidrige Zuweisungen werden nicht verhindert (Vorgabe 3.4, A-10). |
| `WeekPlan` | `Id`, `Week` (`IsoWeek`), `IsApproved` | `Approve(CheckResult)` gelingt nur ohne Verstöße; Unterbesetzung ist kein Hindernis (Vorgabe 3.7). `Revalidate(CheckResult)` nimmt die Freigabe bei Verstößen zurück, setzt sie aber nie (R-1). |
| `WeekPlan` – Ergänzung CR (R-17, R-18) | `AllowsQualificationShortfall` | `SetQualificationShortfallAllowed(bool)`. `Approve` scheitert zusätzlich mit `WeekPlan.HasQualificationShortfalls`, wenn Qualifikationen fehlen und die Einstellung nicht gesetzt ist. `Revalidate` nimmt die Freigabe unter derselben Bedingung zurück (CR-8). Die Einstellung bleibt beim Verlust der Freigabe erhalten (CR-7). |

### 4.2 Wertobjekte

- `IsoWeek` (`Year`, `Number`): `Monday`, `Sunday`, `Days`, `Previous`, `Next`, `FromDate(DateOnly)`, basiert auf `System.Globalization.ISOWeek` (K-6).
- `TimePeriod` (`Start`, `End` als lokale Datums-/Uhrzeitwerte): `Duration`, `Overlaps(other)` (halboffene Intervalle, damit 06–10 und 10–14 sich nicht überschneiden, US-9 AK 2).
- `RuleParameters` (`MinimumRest`, `MaximumDailyWorkingTime` als `TimeSpan`): Beide Werte müssen größer als null sein.
- `QualificationRequirement` (`QualificationId`, `MinimumCount`): Anforderung eines Arbeitsschichttyps; validiert wird im Kontext des `ShiftType` (R-15).

### 4.3 Begründung des Zuschnitts

- **Zuweisungen gehören nicht als Kindobjekte zum `WeekPlan`.** Regeln wirken über Wochengrenzen (K-6, A-4), und Änderungen an Schichttypen und Abwesenheiten betreffen beliebig viele Wochen (A-9, K-9). Ein Aggregat „Woche mit Zuweisungen“ würde diese Abhängigkeiten nicht kapseln, sondern nur erschweren. Zuweisungen sind daher eigenständig und werden über ihr Datum einer Woche zugeordnet.
- **`WeekPlan` hält nur den Freigabestatus.** Ein Plan ohne gespeicherten Datensatz gilt als nicht freigegeben. Der Datensatz entsteht bei der ersten Freigabe. Jede Woche ist so ohne vorheriges Anlegen aufrufbar (A-6).
- **Der Rufdienst ist ein `ShiftType` mit `Kind = OnCall`.** Das entspricht der Vorgabe 3.5 („besonderer Schichttyp“) und erlaubt dieselbe Zuweisungsstruktur. Er wird mit fester Id per Seed angelegt (K-7).
- **Referenzen zwischen Entitäten erfolgen über Ids, nicht über Navigationseigenschaften im Domänenmodell.** Das hält die Domäne frei von Lade- und ORM-Fragen.

### 4.4 Regelprüfung

```
ScheduleContext ──► ScheduleChecker ──► Violations ─┐
 (Woche W,            │  für jede IScheduleRule        │
  ScheduledShifts     │  Evaluate(context)             ├─► CheckResult (WeekCheckService)
  W-1..W+1,           ▼                                │   (Violations, Shortfalls, HasViolations)
  Absences,         Filter: nur Verstöße mit Bezug     │
  RuleParameters)   zu W (A-4)                         │
Schichttypen, ScheduledShifts ──► StaffingAnalyzer ──► Shortfalls ─┤
Schichttypen, ScheduledShifts,                                      │
Mitarbeitende ──► QualificationAnalyzer ──► QualificationShortfalls ┘
```

- `ScheduledShift` ist eine aufgelöste Zuweisung: Zuweisung, Schichtart, Datum und bei Arbeitsschichten der tatsächliche `TimePeriod` inklusive Mitternachtsübergang.
- `IScheduleRule.Evaluate(ScheduleContext)` liefert `Violation`-Objekte. Jede Regel ist eine eigene kleine Klasse (geringe Komplexität, einzeln testbar):
  - `DoubleBookingRule` (Regel 1, K-3): überschneidende Arbeitsschichten derselben Person.
  - `MinimumRestRule` (Regel 2): Abstand zwischen einer Arbeitsschicht und der nächsten, nicht überschneidenden Arbeitsschicht derselben Person < `MinimumRest` (R-10, R-11). Überschneidungen werden ausgelassen (A-2).
  - `MaximumDailyWorkingTimeRule` (Regel 3): Summe der Dauer der Arbeitsschichten je Person und Beginntag > `MaximumDailyWorkingTime` (K-2).
  - `AbsenceRule` (Regel 4): Zuweisung (auch Rufdienst) an einem Tag, den eine Abwesenheit der Person abdeckt (K-8, A-1).
  - `OnCallCoverageRule` (Regel 5): kein Rufdienst oder mehr als ein Rufdienst je Tag der Woche W (A-10). Ohne Person, wenn niemand eingeteilt ist (A-8).
- Die Regeln 1–3 berücksichtigen nur Arbeitsschichten (A-3).
- `Violation`: `Rule` (`RuleKind`), `Date`, `EmployeeIds` (leer bei Rufdienstlücke), `AssignmentIds` (für die Markierung im Plan).
- `StaffingAnalyzer` (statisch, R-13) ermittelt `StaffingShortfall` (`Date`, `ShiftTypeId`, `Actual`, `Required`) für jeden Tag von W und jeden Arbeitsschichttyp (US-14, K-5). `Actual` zählt verschiedene Personen (R-12). Rufdienst und Überbesetzung werden nicht gemeldet (K-7, K-11). Unterbesetzungen sind keine Verstöße und zählen nicht für die Freigabe.
- `QualificationAnalyzer` (statisch, R-16) ermittelt `QualificationShortfall` (`Date`, `ShiftTypeId`, `QualificationId`, `Actual`, `Required`) für jeden Tag von W, jeden Arbeitsschichttyp und jede seiner Anforderungen (CR-1). `Actual` zählt verschiedene eingeteilte Personen mit der Qualifikation (CR-4); eine Person zählt für jede ihrer Qualifikationen (CR-3). Die Qualifikationen der Personen werden zum Zeitpunkt der Prüfung verwendet. Rufdienst und erfüllte Anforderungen werden nicht gemeldet (CR-5, analog K-11). Fehlende Qualifikationen zählen für die Freigabe gemäß R-18.
- `CheckResult` enthält `Violations`, `Shortfalls` und `QualificationShortfalls` sowie `HasViolations` und `HasQualificationShortfalls`.
- **Bezug zur Woche (A-4):** Ein Verstoß gehört zu W, wenn sein Tag in W liegt oder mindestens eine beteiligte Zuweisung in W liegt. Dafür lädt die Anwendungsschicht die Zuweisungen von W-1 bis W+1 (K-6).
- `ScheduleChecker` ist eine reine Funktion ohne Zustand und ohne I/O. Er bekommt die Regeln und `RuleParameters` im Konstruktor.

---

## 5. Anwendungsschicht

- **Services je Fachbereich** (siehe Abschnitt 3) mit asynchronen Methoden, z. B. `QualificationService.CreateAsync(name)`. Es gibt keinen Mediator; ein zusätzliches Paket wäre dafür nicht gerechtfertigt.
- **Ergebnisse:** Erwartbare Fehler (Validierung, Eindeutigkeit, Freigabe nicht möglich) werden als `Result`/`Result<T>` mit sprachneutralem Fehlercode zurückgegeben, z. B. `Qualification.NameRequired` oder `ShiftType.NameNotUnique`. Ausnahmen gibt es nur für Programmierfehler und Infrastrukturfehler, und zwar spezifische Ausnahmetypen (Code-Richtlinien 3).
- **Eindeutigkeit von Namen** (A-7) wird im Service gegen das Repository geprüft. Ein eindeutiger Index in der Datenbank sichert zusätzlich ab.
- **Prüfergebnis einer Woche:** `WeekCheckService.CheckWeekAsync(IsoWeek)` lädt die Zuweisungen von W-1 bis W+1, alle Schichttypen und die Abwesenheiten in diesem Zeitraum, löst die Zuweisungen zu `ScheduledShift` auf, ruft den `ScheduleChecker` und den `StaffingAnalyzer` auf und fasst beide Ergebnisse zu einem `CheckResult` zusammen (R-13). Ergänzung CR: Er lädt zusätzlich alle Mitarbeitenden (`IEmployeeRepository`) und ruft den `QualificationAnalyzer` auf (R-16). Der `ScheduleChecker` wird in `AddApplication` als Singleton registriert und erhält alle registrierten `IScheduleRule`-Implementierungen sowie `RuleParameters`.
- **Lesemodelle:** `WeekScheduleService.GetWeekAsync(IsoWeek)` liefert ein `WeekScheduleDto` mit Tagen, Schichttypen, Zuweisungen (mit Namen), Rufdienst je Tag, Abwesenheiten je Tag, Verstößen, Unterbesetzungen und Freigabestatus. Die Wochenansicht braucht damit genau einen Aufruf. Ergänzung CR: Jede Zelle enthält die fehlenden Qualifikationen mit Name, Ist- und Sollzahl, nach Namen sortiert (CR-6); das DTO enthält zusätzlich die Einstellung `AllowsQualificationShortfall`.
- **Einstellung setzen (R-17):** `WeekScheduleService.SetQualificationShortfallAllowedAsync(IsoWeek, bool)` legt den Plan bei Bedarf an, setzt die Einstellung und speichert über `SaveChangesAndRevalidateAsync`.
- **Neubewertung der Freigaben (K-9, A-4, A-9, R-1, R-2):** `ApprovalRevalidator.RevalidateApprovedPlansAsync()` prüft alle freigegebenen Pläne neu und nimmt die Freigabe bei Verstößen zurück. Folgende Stellen rufen die Methode auf:
  - jeder ändernde Anwendungsfall (Zuweisung, Entfernen, Rufdienst, Schichttyp ändern, Abwesenheit anlegen/ändern/löschen) über `SaveChangesAndRevalidateAsync` statt `IUnitOfWork.SaveChangesAsync`: Speichern, Neubewertung und Speichern der entzogenen Freigaben in einer Transaktion (R-14);
  - der Anwendungsstart nach der Migration (R-2).

  Das Anlegen eines Schichttyps löst keine Neubewertung aus, weil ein neuer Schichttyp keine Zuweisungen hat.

  Ergänzung CR (R-19): Zusätzlich lösen das Anlegen eines Schichttyps, das Ändern von Mitarbeitenden und das Setzen bzw. Abwählen der Einstellung „Unterbesetzung einer Qualifikation erlauben“ die Neubewertung aus. Der vorige Satz gilt damit nicht mehr.

  Begründung: Mit „alle freigegebenen Pläne“ statt einer Berechnung der betroffenen Wochen ist die Logik einfach und vollständig. Auch Schichttyp-Änderungen und wochenübergreifende Abwesenheiten werden ohne Sonderfälle abgedeckt. Bei einem kleinen Team ist der Aufwand vernachlässigbar.
- **Zeit:** Die aktuelle Woche als Standardansicht wird über `TimeProvider` (BCL) ermittelt; das hält Tests deterministisch.

---

## 6. Persistenz

- **EF Core 10 mit SQLite**, `DutyRosterDbContext` in Infrastructure. Mapping über `IEntityTypeConfiguration<T>` je Entität. Die Domänenklassen bleiben frei von EF-Attributen; private Setter und Backing-Fields werden über Fluent API gemappt.
- **Tabellen:** `Qualifications`, `Employees`, `EmployeeQualifications` (n:m über Ids), `ShiftTypes`, `Absences`, `Assignments`, `WeekPlans`.
- **Ergänzung CR:** Tabelle `ShiftTypeQualificationRequirements` (`ShiftTypeId`, `QualificationId`, `MinimumCount`; Schlüssel aus beiden Ids), als `OwnsMany` von `ShiftType` analog `EmployeeQualifications`; Fremdschlüssel zu `Qualifications` mit `Restrict`. Den Fremdschlüssel zu `ShiftTypes` legt EF Core wie bei `EmployeeQualifications` mit Kaskade an; da Schichttypen nicht gelöscht werden (K-10), wirkt sie nie. Spalte `WeekPlans.AllowsQualificationShortfall` (Standard `false`). Eine Migration je Task (T-16-3, T-18-2).
- **Typen:** `DateOnly`/`TimeOnly` mit den Standardkonvertern des SQLite-Providers. Enums werden als Text gespeichert (lesbar, robust gegen Umsortierung).
- **Indizes:** eindeutig auf `Qualifications.Name` und `ShiftTypes.Name` (Sortierung `NOCASE`, siehe Annahme AN-3); eindeutig auf `WeekPlans(Year, Number)`; `Assignments(Date)` und `Absences(EmployeeId, From, To)` für die Abfragen nach Zeitraum.
- **Fremdschlüssel** ohne Kaskadenlöschung. Nur Abwesenheiten werden gelöscht, und sie haben keine abhängigen Daten.
  - Ausnahme: `EmployeeQualifications` wird als Eigentum von `Employee` (`OwnsMany`) abgebildet; EF Core legt den Fremdschlüssel zu `Employees` deshalb mit Kaskade an. Da Mitarbeitende nicht gelöscht werden (K-10), wirkt sie nie. Der Fremdschlüssel zu `Qualifications` ist `Restrict`.
- **Seed:** Der Rufdienst-Schichttyp wird über `HasData` mit fester Id und dem Namen „Rufdienst“ angelegt (K-7).
- **Migrationen** liegen in Infrastructure und werden mit `dotnet ef` erzeugt. Beim Start wendet `Program.cs` sie mit `Database.MigrateAsync()` an (US-1 AK 4); danach folgt die Neubewertung (R-2).
  - `dotnet-ef` ist als lokales Tool in `dotnet-tools.json` eingetragen (`dotnet tool restore`).
  - Neue Migration: `dotnet ef migrations add <Name> --project src/DutyRoster.Infrastructure --startup-project src/DutyRoster.Web --output-dir Persistence/Migrations`
  - Ein Test in `Infrastructure.Tests` schlägt fehl, wenn das Modell Änderungen ohne zugehörige Migration enthält.
- **Verbindungszeichenfolge** in `appsettings.json` (`ConnectionStrings:DutyRoster`). Ein relativer Pfad bezieht sich auf das Inhaltsverzeichnis der Webanwendung; das Verzeichnis der Datenbankdatei wird beim Start angelegt. Fehlt die Verbindungszeichenfolge, startet die Anwendung nicht. Die Datenbankdatei liegt unter `App_Data/` und wird nicht versioniert.
- **Unit of Work:** `IUnitOfWork` wird vom `DbContext` implementiert. Repositories sind scoped und teilen sich den Kontext einer Anfrage.

---

## 7. Oberfläche

Razor Pages mit serverseitigem Rendering, Tailwind CSS mit DaisyUI (Build über die Tailwind-CLI), AlpineJS nur inline für kleine Interaktionen (Dialoge, Auswahlfelder). Alle Formulare funktionieren als klassische POST-Formulare nach dem Muster Post-Redirect-Get mit Antiforgery-Schutz. Alpine verbessert die Bedienung, ist aber für die Funktion nicht nötig.

| Story | Seiten (unter `Pages/`) | Inhalt |
|---|---|---|
| US-1 | `Index`, `Shared/_Layout` | Startseite, Navigation (Dienstplan, Mitarbeitende, Qualifikationen, Schichttypen) |
| US-2 | `Qualifications/Index`, `Create`, `Edit` | Liste, Anlegen, Umbenennen |
| US-3 | `Employees/Index`, `Create`, `Edit` | Liste mit Qualifikationen, Formular mit Mehrfachauswahl aus dem Katalog |
| US-4 | `ShiftTypes/Index`, `Create`, `Edit` | Liste mit Uhrzeiten, Dauer, Bedarf, Kennzeichnung „über Mitternacht“; Rufdienst als ganztägig gekennzeichnet und nicht bearbeitbar |
| US-7 | `Employees/Absences/Index`, `Create`, `Edit` (Löschen als Handler in `Index`) | Abwesenheiten je Person (Route `Employees/{employeeId}/Absences`) |
| US-5, US-6, US-8, US-12–US-15 | `Schedule/Week` mit den Partials `_WeekGrid`, `_OnCallRow`, `_CellContent` (Zuweisungen einer Zelle mit Entfernen und Zuweisen, gemeinsam für Schicht- und Rufdienstzellen), `_AbsenceRow`, `_ViolationSummary`, `_ApprovalStatus` | Wochenansicht, siehe unten |

Ergänzung CR (US-16): Das Schichttyp-Formular enthält je Qualifikation aus dem Katalog ein Auswahlfeld „erforderlich“ und ein Zahlenfeld „Mindestanzahl“; die Liste zeigt die Anforderungen als „Name × Anzahl“.

**Wochenansicht `Schedule/Week`** (Route `Schedule/{year:int}/{week:int}`, ohne Parameter die aktuelle Woche):

- Kopf: KW und Datumsbereich, Navigation Vorwoche/Folgewoche/aktuelle Woche, Sprung zu beliebiger Woche (Jahr und KW als Zahlenfelder), Freigabestatus (Badge) und Schaltfläche „Freigeben“.
- Raster: Spalten Montag bis Sonntag mit Datum; je Arbeitsschichttyp eine Zeile. In jeder Zelle stehen die zugewiesenen Personen (Entfernen-Schaltfläche, Fehlermarkierung bei Beteiligung an einem Verstoß), Ist/Soll mit Warnmarkierung bei Unterbesetzung und ein Formular „Person zuweisen“.
- Zeile „Rufdienst“ je Tag mit Einteilen/Entfernen und Markierung bei Regel 5.
- Zeile „Abwesend“ je Tag mit den abwesenden Personen (US-7 AK 5).
- Zusammenfassung aller Verstöße der Woche mit Person, Tag und Regel in deutscher Sprache (US-8).
- Verstöße werden als Fehler (`error`) dargestellt, Unterbesetzung als Warnung (`warning`). Beide unterscheiden sich durch Farbe und Symbol oder Text (US-14 AK 4).
- PageModel-Handler: `OnGetAsync`, `OnPostAssignAsync`, `OnPostRemoveAsync`, `OnPostAssignOnCallAsync`, `OnPostApproveAsync`. Jeder Handler ruft genau einen Service auf und leitet auf dieselbe Woche um. Ein Fehler beim Freigeben wird mit Begründung angezeigt (über `TempData`).
- Ergänzung CR (US-17, US-18): `_CellContent` zeigt fehlende Qualifikationen als einen gebündelten Warnhinweis (`warning`) mit Name sowie Ist- und Sollzahl je Qualifikation, nicht in `_ViolationSummary` (CR-6). `_ApprovalStatus` enthält die Checkbox „Unterbesetzung einer Qualifikation erlauben“ als eigenes POST-Formular (Handler `OnPostAllowQualificationShortfallAsync`) und nennt bei gesperrter Freigabe den Grund (Verstöße bzw. fehlende Qualifikationen).

**Texte:** Alle sichtbaren Texte sind deutsch und stehen in Razor-Dateien bzw. in `Web/Display` (Zuordnung `RuleKind`, Fehlercodes und `AbsenceKind` → deutscher Text). Domain und Application bleiben sprachneutral. Eine Ressourcen-Lokalisierung (`.resx`) entfällt, weil nur Deutsch unterstützt wird.

---

## 8. Projektparameter

- Abschnitt `Scheduling` in `appsettings.json`:

  ```json
  "Scheduling": {
    "MinimumRest": "11:00:00",
    "MaximumDailyWorkingTime": "10:00:00"
  }
  ```

- `Program.cs` bindet den Abschnitt beim Start, validiert ihn (beide Werte vorhanden und > 0, sonst Abbruch mit klarer Meldung) und registriert eine `RuleParameters`-Instanz als Singleton. Die Werte lassen sich wie üblich auch über Umgebungsvariablen (`Scheduling__MinimumRest`) überschreiben.
- Application und Domain erhalten `RuleParameters` per Konstruktor. Sie kennen weder `IConfiguration` noch `IOptions`. Begründung: Domain bleibt frei von Framework-Abhängigkeiten; Application braucht kein zusätzliches Paket (`Microsoft.Extensions.Options`); die Tests übergeben die Werte direkt.
- Wirkung einer Änderung: nach Neustart, mit Neubewertung freigegebener Pläne beim Start (R-2).
- Keine Standardwerte im Code: Fehlt die Konfiguration, startet die Anwendung nicht. So bleibt die Vorgabe „Parameter in der Konfiguration, nicht im Code“ eindeutig erfüllt.

---

## 9. Teststrategie

| Testprojekt | Gegenstand | Vorgehen |
|---|---|---|
| `Domain.Tests` | Entitäten, Wertobjekte, jede Regel einzeln, `ScheduleChecker` (Wochenbezug A-4), `StaffingAnalyzer`, Freigabebedingung | reine Unit-Tests ohne Abhängigkeiten. Die Akzeptanzkriterien von US-9 bis US-14 werden als Testfälle umgesetzt, Grenzfälle eingeschlossen (genau 11 h, genau 10 h, Mitternacht, Sonntag→Montag, erster/letzter Abwesenheitstag). |
| `Application.Tests` | Services: Validierung, Eindeutigkeit, Zuweisen/Entfernen, Laden der Woche, Freigeben, Neubewertung nach jeder ändernden Operation | handgeschriebene In-Memory-Fakes der Repository-Schnittstellen, `FakeTimeProvider` als eigene kleine Klasse; kein Mocking-Paket |
| `Infrastructure.Tests` | Mapping, Rundreise aller Entitäten, Indizes/Eindeutigkeit, Seed des Rufdienstes, Abfragen nach Zeitraum, Anwendbarkeit der Migrationen | SQLite In-Memory (`DataSource=:memory:` mit offen gehaltener Verbindung), echte Migrationen statt `EnsureCreated` |
| `Web.Tests` | Seiten liefern Status 200 und zentrale Inhalte, Formulare speichern und leiten um, Fehlermeldungen auf Deutsch, Wochenansicht zeigt Verstöße/Unterbesetzung/Status, geänderte Parameter ändern das Prüfverhalten (US-1 AK 5), Neubewertung beim Start | `WebApplicationFactory<Program>` mit eigener SQLite-Datenbank je Test und Konfigurationsüberschreibung. Ein Test sendet erst ein GET, um das Antiforgery-Token zu lesen, dann das POST. Geprüft werden Statuscodes und Textinhalte (kein HTML-Parser-Paket). |

Querschnitt:

- Architekturtests (Abschnitt 2) in `Domain.Tests` und `Application.Tests`.
- Namensschema `Method_Scenario_Expectation`, Arrange/Act/Assert, ein fachlicher Gegenstand je Test, deterministisch (kein `DateTime.Now`, kein Zufall).
- Zeilenabdeckung ≥ 80 % für Domain und Application, gemessen mit Coverlet (Code-Richtlinien 8).
- Das Frontend (Tailwind/Alpine) wird funktional über die Web-Tests und manuell geprüft. Kennzahlen gelten nur für C#.

---

## 10. Benötigte Pakete (Freigabe mit T-1-2 bzw. T-1-4)

Für keines dieser Pakete liegt bisher eine Freigabe vor. Sie werden im jeweiligen Task mit Version zur Freigabe vorgelegt.

| Paket | Projekt | Zweck |
|---|---|---|
| `Microsoft.EntityFrameworkCore.Sqlite` | Infrastructure | Persistenz (Vorgabe 5) |
| `Microsoft.EntityFrameworkCore.Design` | Web (`PrivateAssets=all`) | Migrationen erzeugen |
| `dotnet-ef` (lokales dotnet-Tool) | Repository | Migrationen erzeugen |
| `Microsoft.NET.Test.Sdk`, `xunit.v3`, `xunit.runner.visualstudio` | alle Testprojekte | xUnit (Vorgabe 5) |
| `coverlet.collector` | alle Testprojekte | Zeilenabdeckung |
| `Microsoft.AspNetCore.Mvc.Testing` | Web.Tests | Integrationstests (R-4) |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | Application | DI-Registrierung `AddApplication` (freigegeben mit T-2-2, Version 10.0.15) |
| npm: `tailwindcss`, `@tailwindcss/cli`, `daisyui`, `alpinejs` | Web | Oberfläche (Vorgabe 5), in T-1-4 |

Bewusst nicht vorgesehen: Mediator-, Mapping-, Validierungs-, Mocking-, Assertion- und HTML-Parser-Bibliotheken. Begründung: Der Umfang ist klein, und die BCL und xUnit reichen aus.

---

## 11. Wesentliche Entscheidungen (Übersicht)

| ID | Entscheidung | Begründung |
|---|---|---|
| E-1 | Vier Produktionsprojekte (Domain, Application, Infrastructure, Web) mit je einem Testprojekt | Vorgabe Clean Architecture, US-1 AK 6, T-1-2 |
| E-2 | Fachregeln als einzelne `IScheduleRule`-Klassen in Domain | Einzeln testbar, niedrige Komplexität (CA1502), neue Regeln ohne Änderung bestehender |
| E-3 | Zuweisungen eigenständig, `WeekPlan` nur mit Freigabestatus | Regeln und Änderungen wirken wochenübergreifend (Abschnitt 4.3) |
| E-4 | Rufdienst als geseedeter `ShiftType` mit `Kind = OnCall` | Vorgabe 3.5, K-7; dieselbe Zuweisungsstruktur |
| E-5 | Prüfergebnis wird nicht gespeichert, sondern bei jedem Aufruf berechnet; nur der Freigabestatus wird gespeichert | Das Prüfergebnis ist immer aktuell (US-8 AK 1) und kann keine inkonsistenten Zustände annehmen; gespeicherter Status gemäß R-1 |
| E-6 | Neubewertung aller freigegebenen Pläne nach jeder Änderung und beim Start | Einfach und vollständig, deckt A-4, A-9, K-9, R-2 ab |
| E-7 | `Result` mit Fehlercodes statt Ausnahmen für erwartbare Fehler; deutsche Texte nur in Web | Trennung von Fachlogik und Sprache; Ausnahmen bleiben für echte Fehler |
| E-8 | Projektparameter als `RuleParameters`-Wertobjekt, gebunden in `Program.cs` | Kein Framework in Domain/Application, keine Werte im Code |
| E-9 | Konkrete Services ohne Schnittstellen für PageModels; Schnittstellen nur an der Persistenzgrenze | Abhängigkeitsumkehr dort, wo sie gebraucht wird; Web wird integriert getestet |
| E-10 | Migrationen werden beim Start angewendet | US-1 AK 4, einfacher Betrieb ohne separaten Schritt |

---

## 12. Annahmen

Diese Annahmen sind nicht ausdrücklich vorgegeben. Sie wurden am 26.11.2026 bestätigt.

| ID | Annahme |
|---|---|
| AN-1 | Alle Zeiten sind lokale Wanduhrzeiten ohne Zeitzone. Sommerzeitwechsel werden nicht berücksichtigt; eine Schicht 22:00–06:00 dauert immer 8 h (vgl. US-4 AK 2). |
| AN-2 | Die Anwendung wird jeweils von einer Person bedient. Gleichzeitige Bearbeitung wird nicht behandelt; es gilt „letzte Speicherung gewinnt“. |
| AN-3 | Die Eindeutigkeit von Namen (A-7) gilt ohne Unterscheidung von Groß- und Kleinschreibung und nach Entfernen führender und folgender Leerzeichen. |
| AN-4 | Der Rufdienst-Schichttyp ist vollständig systemseitig und nicht bearbeitbar, also auch nicht umbenennbar (K-7 regelt nur das Löschen). |
| AN-5 | Als Tag eines Verstoßes gegen Regel 1 oder 2 gilt der Beginntag der später beginnenden Schicht. Markiert werden beide beteiligten Zuweisungen. |
| AN-6 | Die Projektparameter sind kleiner als eine Woche. Nur dann reicht die Prüfung gegen Vor- und Folgewoche (K-6) aus. |
| AN-7 | Eine Zuweisung von Mitarbeitenden ist an jedem Tag möglich. Abwesenheiten werden in der Auswahl nicht ausgefiltert, sondern gemäß Regel 4 gemeldet (Vorgabe 3.4). |

---

## 13. Zuordnung Stories → Komponenten

| Story | Domain | Application | Web |
|---|---|---|---|
| US-1 | `Result`, `RuleParameters` | `AddApplication` | Layout, `Program.cs`, Konfiguration |
| US-2 | `Qualification` | `QualificationService` | `Qualifications/*` |
| US-3 | `Employee` | `EmployeeService` | `Employees/*` |
| US-4 | `ShiftType`, `TimePeriod` | `ShiftTypeService` | `ShiftTypes/*` |
| US-5 | `Assignment`, `IsoWeek` | `WeekScheduleService` | `Schedule/Week` |
| US-6 | `Assignment` (Rufdienst) | `WeekScheduleService` | `Schedule/Week` (`_OnCallRow`) |
| US-7 | `Absence` | `AbsenceService` | `Employees/Absences/*`, `_AbsenceRow` |
| US-8 | `IScheduleRule`, `Violation`, `ScheduleChecker`, `CheckResult` | `WeekCheckService`, `WeekScheduleService.GetWeekAsync` | `_WeekGrid`, `_ViolationSummary` |
| US-9 | `DoubleBookingRule` | – | – |
| US-10 | `MinimumRestRule` | – | – |
| US-11 | `MaximumDailyWorkingTimeRule` | – | – |
| US-12 | `OnCallCoverageRule` | – | `_OnCallRow` |
| US-13 | `AbsenceRule` | – | – |
| US-14 | `StaffingAnalyzer`, `StaffingShortfall` | `WeekScheduleService.GetWeekAsync` | `_WeekGrid` |
| US-15 | `WeekPlan` | `ApprovalService`, `ApprovalRevalidator` | `_ApprovalStatus` |
| US-16 | `ShiftType`, `QualificationRequirement` | `ShiftTypeService` | `ShiftTypes/*` |
| US-17 | `QualificationAnalyzer`, `QualificationShortfall`, `CheckResult` | `WeekCheckService`, `WeekScheduleService.GetWeekAsync` | `_CellContent` |
| US-18 | `WeekPlan` | `ApprovalService`, `WeekScheduleService`, `EmployeeService`, `ApprovalRevalidator` | `_ApprovalStatus` |
