# Anforderungen: Dienstplantool

Quelle: `docs/product_specs.md`, ergänzt um die Klärungen vom 26.11.2026 (Abschnitt 2).
Dieses Dokument überführt die Vorgabe in ein Epic, User Stories mit Akzeptanzkriterien und Tasks.

Konventionen:

- Story-IDs: `US-<n>`; Task-IDs: `T-<n>-<m>` (n: Story, m: laufende Nummer innerhalb der Story).
- Jeder Task gehört zu genau einer Story. Jeder Task gilt erst als erledigt, wenn die Definition of Done aus `docs/coding_guidelines.md` (Abschnitt 8) erfüllt ist; zugehörige Tests sind Bestandteil des Tasks.
- Akzeptanzkriterien (AK) sind im Format *Gegeben / Wenn / Dann* oder als prüfbare Aussage formuliert.

---

## 1. Epic

### E-1: Wochendienstplanung mit Regelprüfung

Als Planende/r möchte ich Mitarbeitende, Qualifikationen, Schichttypen und Abwesenheiten pflegen, Wochenpläne mit Schichten und Rufdienst erstellen und dabei fachliche Regelverstöße angezeigt bekommen, damit ich regelkonforme Pläne erstellen und freigeben kann.

Nutzergruppe: ausschließlich Planende. Mitarbeitende sind Datenobjekte, keine Nutzer.

Außerhalb des Umfangs (Vorgabe Abschnitt 6): Authentifizierung, Rechteverwaltung, Mehrmandantenbetrieb, rechtliche Vorgaben (z. B. Arbeitszeitrecht), Schnittstellen, Export, Benachrichtigungen.

---

## 2. Geklärte Festlegungen

| ID | Festlegung |
|---|---|
| K-1 | Jeder Arbeitsschichttyp hat einen Beginn und ein Ende (Uhrzeit), von den Planenden festgelegt. Der Rufdienst ist ganztägig und hat keine Uhrzeiten. |
| K-2 | Schichten über Mitternacht sind erlaubt (Ende vor oder gleich Beginn). Eine solche Schicht gehört zum Kalendertag ihres Beginns; ihre gesamte Arbeitszeit zählt für diesen Tag. Die Ruhezeit wird über die Tagesgrenze hinweg berechnet. |
| K-3 | Doppelbelegung liegt vor, wenn sich die Zeiträume zweier Arbeitsschichten derselben Person überschneiden. |
| K-4 | Qualifikationen werden gepflegt, Mitarbeitenden zugeordnet und angezeigt. Es gibt keine Qualifikationsprüfung bei Zuweisungen. |
| K-5 | Der Personalbedarf eines Schichttyps gilt für jeden der sieben Wochentage gleich. |
| K-6 | Eine Woche ist eine ISO-Kalenderwoche (Montag bis Sonntag); je Woche gibt es einen Plan. Mindestruhezeit und maximale Tagesarbeitszeit werden auch gegen Zuweisungen der Vor- und der Folgewoche geprüft. Eine Schicht, die am Sonntag beginnt und über Mitternacht geht, gehört zur Woche ihres Beginns. |
| K-7 | Der Rufdienst ist ein systemseitig vorgegebener Schichttyp. Er kann nicht gelöscht werden und hat keine Uhrzeiten. Eine Rufdienstlücke wird ausschließlich als Regelverstoß 5 angezeigt, nicht zusätzlich als Unterbesetzung. |
| K-8 | Regel 4 (Einsatz während Abwesenheit) gilt auch für den Rufdienst. Abwesenheiten sind ganztägig, können mehrtägig sein und Wochengrenzen überschreiten. Abwesenheiten können angelegt, geändert und gelöscht werden. |
| K-9 | Freigegebene Pläne bleiben bearbeitbar. Entsteht in einem freigegebenen Plan ein Regelverstoß oder eine Rufdienstlücke (auch durch eine Änderung außerhalb des Plans, z. B. eine neue Abwesenheit), verliert der Plan automatisch den Freigabestatus. |
| K-10 | Mitarbeitende, Schichttypen und Qualifikationen können angelegt, geändert und aufgelistet, aber nicht gelöscht werden. Qualifikationen bilden einen eigenen gepflegten Katalog. |
| K-11 | Eine Überbesetzung (mehr Personen als der Bedarf) wird weder als Verstoß noch als Hinweis angezeigt. |

## 3. Abgeleitete Festlegungen

Diese Punkte folgen aus Vorgabe und Klärungen, sind dort aber nicht ausdrücklich geregelt. Sie wurden am 26.11.2026 bestätigt.

| ID | Festlegung | Herleitung |
|---|---|---|
| A-1 | Regel 4 bei Schichten über Mitternacht: Maßgeblich ist der Kalendertag des Schichtbeginns. | analog K-2 |
| A-2 | Überschneiden sich zwei Arbeitsschichten, wird nur Regel 1 (Doppelbelegung) gemeldet, nicht zusätzlich Regel 2. | Regel 2 setzt zwei aufeinanderfolgende Schichten voraus |
| A-3 | Der Rufdienst wird bei den Regeln 1, 2 und 3 nicht berücksichtigt. | Vorgabe 3.5 („zählt nicht als Arbeitszeit“), Regeln 1 und 2 nennen „Arbeitsschichten“ |
| A-4 | Ein wochenübergreifender Verstoß (Regel 2 oder 3) wird an allen beteiligten Zuweisungen angezeigt und zählt für die Freigabe in jeder Woche, in der eine beteiligte Zuweisung liegt. | K-6, K-9 |
| A-5 | Eine manuelle Rücknahme der Freigabe ist nicht vorgesehen. | weder Vorgabe noch K-9 nennen sie |
| A-6 | Für jede Kalenderwoche kann der Plan aufgerufen werden; zwischen Wochen wird navigiert. Ein Plan ohne Zuweisungen ist nicht freigebbar (er hat Rufdienstlücken). | Vorgabe 3.3, 3.7 |
| A-7 | Validierung: Namen sind Pflichtfelder; Namen von Qualifikationen und Schichttypen sind eindeutig; der Personalbedarf ist eine ganze Zahl ≥ 1; Beginn und Ende eines Schichttyps sind verschieden; bei Abwesenheiten gilt „bis“ ≥ „von“. | nicht vorgegeben, erforderlich für eine prüfbare Eingabe |
| A-8 | Bei einer Rufdienstlücke ohne eingeteilte Person entfällt die Angabe der Person in der Verstoßmeldung. | Vorgabe 3.4 |
| A-9 | Änderungen an Schichttypen (z. B. Uhrzeiten) wirken auf bestehende Zuweisungen; die Regelprüfung wird für alle betroffenen Pläne neu ausgewertet. | Vorgabe 3.4 („jede Änderung“) |
| A-10 | Für eine Person kann am selben Tag mehrfach Rufdienst und können mehrere Personen am selben Tag in den Rufdienst eingeteilt werden; beides wird nicht verhindert, sondern gemäß Regel 5 gemeldet. | Vorgabe 3.4, Regel 5 |

---

## 4. User Stories

### US-1: Technische Grundlage (Enabler)

Als Entwicklungsteam möchten wir eine lauffähige Lösungsstruktur nach Clean Architecture, damit die fachlichen Stories darauf aufbauen können.

**Akzeptanzkriterien**

1. `docs/architecture.md` beschreibt Projekte, Schichten und erlaubte Abhängigkeiten; Abhängigkeiten zeigen nur nach innen.
2. Die Lösung baut mit `-warnaserror` ohne Fehler und Warnungen.
3. Die Webanwendung (Razor Pages) startet und zeigt eine deutschsprachige Startseite mit Navigation, gestaltet mit Tailwind CSS und DaisyUI.
4. EF Core mit SQLite ist eingerichtet; die Datenbank wird über Migrationen erzeugt.
5. Mindestruhezeit (Standard 11 h) und maximale Tagesarbeitszeit (Standard 10 h) werden aus der Konfiguration gelesen; eine Änderung der Konfiguration ändert das Prüfverhalten ohne Codeänderung.
6. Je Produktionsprojekt existiert ein xUnit-Testprojekt; alle Tests laufen grün.

**Tasks**

- T-1-1: `docs/architecture.md` erstellen (Projekte, Schichten, Abhängigkeitsregeln, Ablage von Fachregeln).
- T-1-2: Lösung und Projekte (Domain, Application, Infrastructure, Web) sowie Testprojekte anlegen; Build ohne Warnungen.
- T-1-3: EF Core mit SQLite in Infrastructure einrichten (DbContext, Verbindungszeichenfolge, Migrationsablauf).
- T-1-4: Frontend-Grundlage: Tailwind-CLI-Build mit DaisyUI, AlpineJS, Layout mit Navigation, deutsche Startseite. (Benötigte npm-Pakete vorab zur Freigabe vorlegen.)
- T-1-5: Projektparameter Mindestruhezeit und maximale Tagesarbeitszeit als typisierte Konfiguration bereitstellen, inkl. Tests.

---

### US-2: Qualifikationen pflegen

Als Planende/r möchte ich einen Katalog von Qualifikationen pflegen, damit ich sie Mitarbeitenden zuordnen kann.

**Akzeptanzkriterien**

1. Wenn ich eine Qualifikation mit einem Namen anlege, dann erscheint sie in der Liste der Qualifikationen.
2. Wenn ich den Namen einer Qualifikation ändere, dann wird der neue Name in der Liste und bei allen zugeordneten Mitarbeitenden angezeigt.
3. Wenn ich eine Qualifikation ohne Namen oder mit einem bereits vorhandenen Namen speichere, dann wird sie nicht gespeichert und eine deutschsprachige Fehlermeldung angezeigt.
4. Es gibt keine Funktion zum Löschen von Qualifikationen.

**Tasks**

- T-2-1: Domänenmodell Qualifikation mit Validierung (Pflichtname, Eindeutigkeit), inkl. Tests.
- T-2-2: Anwendungsfälle Anlegen, Ändern, Auflisten sowie Persistenz (EF-Konfiguration, Migration), inkl. Tests.
- T-2-3: Razor Pages Liste, Anlegen, Bearbeiten.

---

### US-3: Mitarbeitende pflegen

Als Planende/r möchte ich Mitarbeitende mit Namen und Qualifikationen pflegen, damit ich sie im Dienstplan einteilen kann.

**Akzeptanzkriterien**

1. Wenn ich eine Person mit Namen und null bis mehreren Qualifikationen aus dem Katalog anlege, dann erscheint sie mit diesen Qualifikationen in der Liste der Mitarbeitenden.
2. Wenn ich Name oder Qualifikationen einer Person ändere, dann zeigt die Liste die geänderten Daten.
3. Wenn ich eine Person ohne Namen speichere, dann wird sie nicht gespeichert und eine deutschsprachige Fehlermeldung angezeigt.
4. Es gibt keine Funktion zum Löschen von Mitarbeitenden.

**Tasks**

- T-3-1: Domänenmodell Mitarbeitende mit Qualifikationszuordnung und Validierung, inkl. Tests.
- T-3-2: Anwendungsfälle Anlegen, Ändern, Auflisten sowie Persistenz (EF-Konfiguration, Migration), inkl. Tests.
- T-3-3: Razor Pages Liste, Anlegen, Bearbeiten mit Auswahl der Qualifikationen.

---

### US-4: Schichttypen pflegen

Als Planende/r möchte ich Schichttypen mit Name, Beginn, Ende und Personalbedarf definieren, damit ich Schichten planen kann.

**Akzeptanzkriterien**

1. Wenn ich einen Schichttyp mit Name, Beginn, Ende und Personalbedarf anlege, dann erscheint er in der Liste der Schichttypen mit Uhrzeiten, Dauer und Bedarf.
2. Gegeben Beginn 22:00 und Ende 06:00, dann wird der Schichttyp als Schicht über Mitternacht mit 8 h Dauer gespeichert.
3. Wenn ich Name, Uhrzeiten oder Personalbedarf eines Schichttyps ändere, dann zeigt die Liste die geänderten Daten und die Regelprüfung berücksichtigt die neuen Werte (A-9).
4. Wenn Name fehlt oder doppelt ist, der Bedarf keine ganze Zahl ≥ 1 ist oder Beginn gleich Ende ist, dann wird nicht gespeichert und eine deutschsprachige Fehlermeldung angezeigt.
5. Der Rufdienst ist ohne Zutun der Planenden vorhanden, als ganztägig gekennzeichnet, hat keine Uhrzeiten und kann nicht gelöscht werden.
6. Es gibt keine Funktion zum Löschen von Schichttypen.

**Tasks**

- T-4-1: Domänenmodell Schichttyp (Arbeitsschicht mit Beginn, Ende, Dauer, Mitternachtsübergang; Rufdienst als ganztägiger Sondertyp) mit Validierung, inkl. Tests.
- T-4-2: Anwendungsfälle Anlegen, Ändern, Auflisten sowie Persistenz inkl. Bereitstellung des Rufdienst-Schichttyps (Seed), inkl. Tests.
- T-4-3: Razor Pages Liste, Anlegen, Bearbeiten.

---

### US-5: Wochenplan anzeigen und Arbeitsschichten zuweisen

Als Planende/r möchte ich einen Wochenplan sehen und Mitarbeitenden Arbeitsschichten zuweisen oder Zuweisungen entfernen, damit ich die Woche besetzen kann.

**Akzeptanzkriterien**

1. Der Plan zeigt eine ISO-Kalenderwoche von Montag bis Sonntag mit Datum je Tag; ich kann zur Vor- und Folgewoche wechseln und eine beliebige Woche aufrufen.
2. Wenn ich einer Person an einem Tag eine Arbeitsschicht zuweise, dann erscheint die Zuweisung an diesem Tag im Plan; Regelverstöße verhindern die Zuweisung nicht.
3. Eine Schicht über Mitternacht wird beim Tag ihres Beginns angezeigt; beginnt sie am Sonntag, erscheint sie im Plan dieser Woche.
4. Wenn ich eine Zuweisung entferne, dann ist sie nicht mehr im Plan sichtbar.
5. Zuweisungen bleiben nach einem Neustart der Anwendung erhalten.

**Tasks**

- T-5-1: Domänenmodell Wochenplan und Zuweisung (Person, Schichttyp, Kalendertag; tatsächlicher Zeitraum inkl. Mitternachtsübergang), inkl. Tests.
- T-5-2: Anwendungsfälle Woche laden, Zuweisen, Zuweisung entfernen sowie Persistenz, inkl. Tests.
- T-5-3: Razor Page Wochenansicht mit Wochennavigation, Zuweisen und Entfernen.

---

### US-6: Rufdienst einteilen

Als Planende/r möchte ich für jeden Kalendertag eine Person im Rufdienst einteilen, damit der Rufdienst abgedeckt ist.

**Akzeptanzkriterien**

1. Wenn ich einer Person für einen Tag den Rufdienst zuweise, dann wird sie im Plan als Rufdienst dieses Tages angezeigt.
2. Eine Person kann am selben Tag zusätzlich eine Arbeitsschicht haben; dies erzeugt keinen Verstoß.
3. Für den Rufdienst wird keine Qualifikation verlangt.
4. Eine Rufdienst-Einteilung kann entfernt werden.
5. Mehrere Rufdienst-Einteilungen an einem Tag werden nicht verhindert (Meldung gemäß US-12).

**Tasks**

- T-6-1: Anwendungsfälle Rufdienst einteilen und entfernen, inkl. Tests.
- T-6-2: Rufdienstzeile je Tag in der Wochenansicht mit Einteilen und Entfernen.

---

### US-7: Abwesenheiten erfassen

Als Planende/r möchte ich Abwesenheiten von Mitarbeitenden erfassen, damit Einsätze während einer Abwesenheit erkannt werden.

**Akzeptanzkriterien**

1. Wenn ich für eine Person eine Abwesenheit mit Zeitraum (von, bis; ganztägig) und Art (Urlaub, Krankheit, Sonstiges) anlege, dann erscheint sie in der Abwesenheitsliste der Person.
2. Eine Abwesenheit kann mehrere Tage umfassen und über Wochengrenzen reichen.
3. Abwesenheiten können geändert und gelöscht werden.
4. Wenn „bis“ vor „von“ liegt oder die Art fehlt, dann wird nicht gespeichert und eine deutschsprachige Fehlermeldung angezeigt.
5. Abwesenheiten sind im Wochenplan an den betroffenen Tagen bei der Person erkennbar.

**Tasks**

- T-7-1: Domänenmodell Abwesenheit mit Art und Validierung, inkl. Tests.
- T-7-2: Anwendungsfälle Anlegen, Ändern, Löschen, Auflisten je Person sowie Persistenz, inkl. Tests.
- T-7-3: Razor Pages zur Pflege der Abwesenheiten je Person; Kennzeichnung im Wochenplan.

---

### US-8: Regelverstöße im Plan anzeigen

Als Planende/r möchte ich Regelverstöße direkt im Plan sehen, damit ich sie beheben kann.

**Akzeptanzkriterien**

1. Nach jeder Zuweisung, jedem Entfernen und jeder Änderung an Stammdaten oder Abwesenheiten zeigt der Plan den aktuellen Prüfstand ohne weitere Aktion.
2. Jeder Verstoß wird an der betroffenen Stelle im Plan markiert und nennt Person, Tag und verletzte Regel in deutscher Sprache (bei Rufdienstlücke ohne Person gemäß A-8).
3. Der Plan zeigt eine Zusammenfassung aller Verstöße der Woche.
4. Ein Plan ohne Verstöße zeigt keine Verstoßmarkierungen.

**Tasks**

- T-8-1: Prüfmechanismus in der Domäne: Schnittstelle für Regeln, Ergebnisobjekt Verstoß (Regel, Person, Tag, betroffene Zuweisungen), Auswertung eines Plans inkl. Zuweisungen der Vor- und Folgewoche, inkl. Tests.
- T-8-2: Anwendungsfall „Prüfergebnis einer Woche ermitteln“, inkl. Tests.
- T-8-3: Darstellung der Verstöße (Markierung je Zelle, Zusammenfassung) in der Wochenansicht.

---

### US-9: Regel 1 – Doppelbelegung

Als Planende/r möchte ich erkennen, wenn eine Person gleichzeitig mehreren Arbeitsschichten zugewiesen ist.

**Akzeptanzkriterien**

1. Gegeben zwei Arbeitsschichten derselben Person mit sich überschneidenden Zeiträumen, dann wird ein Verstoß „Doppelbelegung“ gemeldet.
2. Gegeben zwei Arbeitsschichten am selben Tag ohne Überschneidung (z. B. 06:00–10:00 und 10:00–14:00), dann wird keine Doppelbelegung gemeldet.
3. Eine Schicht über Mitternacht, die sich mit einer Schicht des Folgetags überschneidet, wird als Doppelbelegung gemeldet, auch über die Wochengrenze.
4. Rufdienst-Einteilungen erzeugen keine Doppelbelegung (A-3).

**Tasks**

- T-9-1: Regel Doppelbelegung in der Domäne, inkl. Tests zu den AK.

---

### US-10: Regel 2 – Mindestruhezeit

Als Planende/r möchte ich erkennen, wenn zwischen zwei Arbeitsschichten einer Person die Mindestruhezeit unterschritten wird.

**Akzeptanzkriterien**

1. Gegeben Mindestruhezeit 11 h, Schicht A endet 22:00, Schicht B beginnt am Folgetag 08:00 (10 h), dann wird ein Verstoß „Mindestruhezeit“ gemeldet.
2. Gegeben genau 11 h Abstand, dann wird kein Verstoß gemeldet.
3. Die Ruhezeit wird über Tagesgrenzen und über Wochengrenzen (Vor- und Folgewoche) berechnet.
4. Sich überschneidende Schichten werden nicht als Mindestruhezeit-Verstoß gemeldet (A-2).
5. Rufdienst-Einteilungen werden nicht berücksichtigt (A-3).
6. Wird die Mindestruhezeit in der Konfiguration geändert, gilt der neue Wert.

**Tasks**

- T-10-1: Regel Mindestruhezeit in der Domäne mit konfiguriertem Wert, inkl. Tests zu den AK.

---

### US-11: Regel 3 – Maximale Tagesarbeitszeit

Als Planende/r möchte ich erkennen, wenn die Arbeitszeit einer Person an einem Kalendertag die maximale Tagesarbeitszeit überschreitet.

**Akzeptanzkriterien**

1. Gegeben maximal 10 h und Arbeitsschichten einer Person an einem Tag mit zusammen 10,5 h, dann wird ein Verstoß „Maximale Tagesarbeitszeit“ gemeldet.
2. Gegeben zusammen genau 10 h, dann wird kein Verstoß gemeldet.
3. Die Arbeitszeit einer Schicht über Mitternacht zählt vollständig zum Tag ihres Beginns (K-2).
4. Rufdienst zählt nicht als Arbeitszeit.
5. Wird der Höchstwert in der Konfiguration geändert, gilt der neue Wert.

**Tasks**

- T-11-1: Regel maximale Tagesarbeitszeit in der Domäne mit konfiguriertem Wert, inkl. Tests zu den AK.

---

### US-12: Regel 5 – Rufdienstlücke

Als Planende/r möchte ich erkennen, wenn an einem Tag niemand oder mehr als eine Person im Rufdienst eingeteilt ist.

**Akzeptanzkriterien**

1. Gegeben ein Tag ohne Rufdienst-Einteilung, dann wird für diesen Tag ein Verstoß „Rufdienstlücke“ gemeldet.
2. Gegeben ein Tag mit zwei oder mehr Rufdienst-Einteilungen, dann wird für diesen Tag ein Verstoß gemeldet, der die eingeteilten Personen nennt.
3. Gegeben genau eine Rufdienst-Einteilung, dann wird kein Verstoß gemeldet.
4. Eine Rufdienstlücke wird nicht zusätzlich als Unterbesetzung angezeigt (K-7).

**Tasks**

- T-12-1: Regel Rufdienstlücke in der Domäne, inkl. Tests zu den AK.

---

### US-13: Regel 4 – Einsatz während Abwesenheit

Als Planende/r möchte ich erkennen, wenn eine Person während einer erfassten Abwesenheit eingeteilt ist.

**Akzeptanzkriterien**

1. Gegeben eine Abwesenheit einer Person und eine Arbeitsschicht dieser Person an einem Tag im Zeitraum, dann wird ein Verstoß „Einsatz während Abwesenheit“ gemeldet.
2. Dasselbe gilt für eine Rufdienst-Einteilung (K-8).
3. Wird eine Abwesenheit nachträglich angelegt oder geändert, werden bestehende Zuweisungen im Zeitraum als Verstoß markiert; wird sie gelöscht oder verkürzt, entfällt die Markierung.
4. Maßgeblich bei Schichten über Mitternacht ist der Tag des Schichtbeginns (A-1).
5. Erster und letzter Tag des Zeitraums gehören zur Abwesenheit.

**Tasks**

- T-13-1: Regel Einsatz während Abwesenheit in der Domäne, inkl. Tests zu den AK.

---

### US-14: Unterbesetzung anzeigen

Als Planende/r möchte ich sehen, wenn einer Schicht weniger Personen zugewiesen sind als benötigt.

**Akzeptanzkriterien**

1. Gegeben ein Schichttyp mit Bedarf 3 und an einem Tag 2 Zuweisungen, dann wird für diesen Tag und Schichttyp eine Unterbesetzung mit Ist- und Sollzahl angezeigt.
2. Die Unterbesetzung wird für jeden der sieben Wochentage geprüft, auch an Tagen ohne Zuweisung dieses Schichttyps.
3. Gegeben Zuweisungen gleich oder größer als der Bedarf, dann wird nichts angezeigt (K-11).
4. Die Unterbesetzung ist optisch von Regelverstößen unterscheidbar und verhindert die Freigabe nicht.
5. Der Rufdienst wird nicht auf Unterbesetzung geprüft (K-7).

**Tasks**

- T-14-1: Ermittlung der Unterbesetzung je Tag und Schichttyp in der Domäne, inkl. Tests.
- T-14-2: Darstellung der Unterbesetzung in der Wochenansicht.

---

### US-15: Wochenplan freigeben

Als Planende/r möchte ich einen regelkonformen Wochenplan freigeben und seinen Status sehen.

**Akzeptanzkriterien**

1. Gegeben ein Plan ohne Regelverstöße und ohne Rufdienstlücke, dann kann ich ihn freigeben, und der Status „Freigegeben“ wird angezeigt.
2. Gegeben ein Plan mit mindestens einem Regelverstoß oder einer Rufdienstlücke, dann ist die Freigabe nicht möglich und der Grund wird angezeigt.
3. Eine Unterbesetzung verhindert die Freigabe nicht.
4. Ein freigegebener Plan bleibt bearbeitbar.
5. Entsteht in einem freigegebenen Plan ein Regelverstoß oder eine Rufdienstlücke – durch Änderungen im Plan, an Schichttypen, an Abwesenheiten oder an Zuweisungen der Vor- bzw. Folgewoche (A-4) –, dann verliert der Plan den Freigabestatus und zeigt „Nicht freigegeben“.
6. Der Status bleibt nach einem Neustart der Anwendung erhalten.

**Tasks**

- T-15-1: Freigabestatus im Domänenmodell Wochenplan mit Freigabebedingung und automatischem Statusverlust, inkl. Tests.
- T-15-2: Anwendungsfall Freigeben sowie Neubewertung des Status nach jeder relevanten Änderung (Zuweisungen, Schichttypen, Abwesenheiten), Persistenz, inkl. Tests.
- T-15-3: Statusanzeige und Freigabeaktion in der Wochenansicht.

---

## 5. Rückverfolgbarkeit

| Vorgabe | Stories |
|---|---|
| 3.1 Mitarbeitende | US-2, US-3 |
| 3.2 Schichttypen | US-4 |
| 3.3 Dienstplan | US-5 |
| 3.4 Regelprüfung | US-8, US-14 |
| 3.5 Rufdienst | US-4, US-6, US-12 |
| 3.6 Abwesenheiten | US-7, US-13 |
| 3.7 Planfreigabe | US-15 |
| 4.1 Doppelbelegung | US-9 |
| 4.2 Mindestruhezeit | US-10 |
| 4.3 Maximale Tagesarbeitszeit | US-11 |
| 4.4 Einsatz während Abwesenheit | US-13 |
| 4.5 Rufdienstlücke | US-12 |
| 4 Konfigurierbare Parameter | US-1 |
| 5 Technische Rahmenbedingungen | US-1 |

---

## 6. Change Request: Mindestbesetzung je Qualifikation

Quelle: `docs/change_request.md`, ergänzt um die Klärungen vom 27.11.2026. Die Abschnitte 1 bis 5 bleiben unverändert. Wo dieser Abschnitt ihnen widerspricht, gilt dieser Abschnitt.

### 6.1 Abgelöste Festlegungen

| Bisher | Ablösung |
|---|---|
| K-4 „Es gibt keine Qualifikationsprüfung bei Zuweisungen.“ | Gilt weiterhin für die Zuweisung selbst: Zuweisungen werden nicht verhindert. Zusätzlich wird je Arbeitsschicht und Tag geprüft, ob die Mindestanzahl je Qualifikation erreicht ist (CR-1). |
| Vorgabe 3.7 und US-15 AK 1–3 (Freigabe nur ohne Regelverstöße und Rufdienstlücken; Unterbesetzung verhindert die Freigabe nicht) | Eine fehlende Qualifikation verhindert die Freigabe zusätzlich, außer für die Woche ist „Unterbesetzung einer Qualifikation erlauben“ gesetzt (CR-7). Für die Unterbesetzung der Personalanzahl bleibt es dabei: Sie verhindert die Freigabe nicht. |

### 6.2 Festlegungen

| ID | Festlegung |
|---|---|
| CR-1 | Je Arbeitsschichttyp kann für jede Qualifikation aus dem Katalog eine Mindestanzahl qualifizierter Personen festgelegt werden. Je Qualifikation gibt es höchstens eine Anforderung. Die Anforderungen gelten für jeden der sieben Wochentage gleich (analog K-5). |
| CR-2 | Die Mindestanzahl ist eine ganze Zahl ≥ 1 und höchstens so groß wie der Personalbedarf des Schichttyps. Die Summe aller Mindestanzahlen darf den Personalbedarf übersteigen (wegen CR-3). |
| CR-3 | Eine Person mit mehreren geforderten Qualifikationen zählt für jede dieser Qualifikationen. |
| CR-4 | Gezählt werden verschiedene Personen. Ist dieselbe Person derselben Schicht am selben Tag zweimal zugewiesen, zählt sie einmal (analog R-12). |
| CR-5 | Der Rufdienst hat keine Qualifikationsanforderungen (K-7, US-6 AK 3). |
| CR-6 | Eine fehlende Qualifikation wird wie eine Unterbesetzung als Warnung in der betroffenen Zelle angezeigt, nicht in der Zusammenfassung der Verstöße. Fehlen in einer Zelle mehrere Qualifikationen, werden sie in einem Hinweis gebündelt, mit Name sowie Ist- und Sollzahl je Qualifikation. |
| CR-7 | Je Woche gibt es die Einstellung „Unterbesetzung einer Qualifikation erlauben“. Sie hebt nur die Sperre durch fehlende Qualifikationen auf, nicht die durch Regelverstöße oder Rufdienstlücken. Die Einstellung ist jederzeit änderbar und wird gespeichert. Sie bleibt auch gesetzt, wenn der Plan die Freigabe verliert. |
| CR-8 | Ein freigegebener Plan ohne gesetzte Einstellung (CR-7) verliert die Freigabe automatisch, sobald eine Qualifikation fehlt (analog K-9). Auslöser können Änderungen an Zuweisungen, an Qualifikationsanforderungen oder Personalbedarf eines Schichttyps, an den Qualifikationen einer Person sowie das Abwählen der Einstellung sein. R-1 gilt entsprechend: Nur eine erneute manuelle Freigabe stellt die Freigabe wieder her. |
| CR-9 | Es gibt keine automatische Planung und keine Vorschläge, welche Person eine fehlende Qualifikation abdecken könnte. |

---

### US-16: Qualifikationsanforderungen je Schichttyp pflegen

Als Planende/r möchte ich je Arbeitsschichttyp festlegen, wie viele Personen mit einer bestimmten Qualifikation mindestens erforderlich sind, damit fehlende Qualifikationen erkannt werden.

**Akzeptanzkriterien**

1. Wenn ich einen Arbeitsschichttyp anlege oder bearbeite, dann kann ich für jede Qualifikation aus dem Katalog wählen, ob sie erforderlich ist, und eine Mindestanzahl angeben (CR-1).
2. Wenn ich speichere, dann zeigt die Liste der Schichttypen die Anforderungen mit Qualifikation und Mindestanzahl; beim Bearbeiten sind sie vorausgewählt.
3. Wenn die Mindestanzahl keine ganze Zahl ≥ 1 ist oder den Personalbedarf übersteigt, dann wird nicht gespeichert und eine deutschsprachige Fehlermeldung angezeigt (CR-2). Das gilt auch, wenn der Personalbedarf unter eine bestehende Mindestanzahl gesenkt wird.
4. Die Summe der Mindestanzahlen darf den Personalbedarf übersteigen (CR-2).
5. Wenn ich eine Qualifikation umbenenne, dann zeigt die Liste der Schichttypen den neuen Namen.
6. Für den Rufdienst können keine Qualifikationsanforderungen festgelegt werden (CR-5).
7. Wenn ich die Anforderungen eines Schichttyps ändere, dann berücksichtigt die Prüfung die neuen Werte, und freigegebene Pläne werden neu bewertet (A-9, CR-8).

**Tasks**

- T-16-1: `docs/architecture.md` fortschreiben: Qualifikationsanforderung am Schichttyp, Ermittlung fehlender Qualifikationen, erweitertes `CheckResult`, Einstellung am `WeekPlan`, neue Freigabebedingung, Neubewertung auch nach Änderungen an Mitarbeitenden, Tabellen und Migration.
- T-16-2: Domänenmodell: Qualifikationsanforderung (Qualifikation, Mindestanzahl) als Wertobjekt am Arbeitsschichttyp mit Validierung (CR-1, CR-2, CR-5), inkl. Tests.
- T-16-3: Anwendungsfälle Anlegen, Ändern, Auflisten mit Anforderungen (Prüfung, dass die Qualifikation im Katalog existiert; Neubewertung beim Ändern) sowie Persistenz (EF-Konfiguration, Migration), inkl. Tests.
- T-16-4: Razor Pages: Schichttyp-Formular mit Auswahl je Qualifikation und Mindestanzahl, Anzeige der Anforderungen in der Liste, deutsche Fehlertexte.

---

### US-17: Fehlende Qualifikationen anzeigen

Als Planende/r möchte ich sehen, wenn in einer Schicht weniger qualifizierte Personen eingeteilt sind als gefordert, und welche Qualifikationen fehlen.

**Akzeptanzkriterien**

1. Gegeben ein Schichttyp mit der Anforderung 2× „Notfall“ und an einem Tag eine eingeteilte Person mit „Notfall“, dann zeigt die Zelle eine fehlende Qualifikation „Notfall 1 von 2“.
2. Die Prüfung erfolgt für jeden der sieben Wochentage, auch an Tagen ohne Zuweisung dieses Schichttyps (analog US-14 AK 2).
3. Fehlen in einer Zelle mehrere Qualifikationen, dann werden sie in einem gebündelten Hinweis mit Name sowie Ist- und Sollzahl je Qualifikation angezeigt (CR-6).
4. Gegeben eine Person mit den Qualifikationen „Arzt“ und „Notfall“ und die Anforderungen 1× „Arzt“ und 1× „Notfall“, dann fehlt keine Qualifikation (CR-3).
5. Dieselbe Person, die derselben Schicht am selben Tag zweimal zugewiesen ist, zählt einmal (CR-4).
6. Gegeben genug qualifizierte Personen, dann wird nichts angezeigt (analog K-11). Eine fehlende Qualifikation wird auch angezeigt, wenn der Personalbedarf erfüllt ist; Unterbesetzung und fehlende Qualifikation können gleichzeitig angezeigt werden.
7. Der Hinweis ist wie die Unterbesetzung als Warnung dargestellt und von Regelverstößen unterscheidbar; er erscheint nicht in der Zusammenfassung der Verstöße (CR-6).
8. Ändern sich die Qualifikationen einer Person oder die Anforderungen eines Schichttyps, dann zeigt der Plan ohne weitere Aktion den aktuellen Stand (US-8 AK 1).
9. Der Rufdienst wird nicht auf Qualifikationen geprüft (CR-5).

**Tasks**

- T-17-1: Ermittlung fehlender Qualifikationen je Tag und Arbeitsschichttyp in der Domäne (reine Funktion, eigenes Ergebnisobjekt mit Tag, Schichttyp, Qualifikation, Ist- und Sollzahl), inkl. Tests zu den AK.
- T-17-2: `WeekCheckService` (lädt zusätzlich die Qualifikationen der Mitarbeitenden) und `CheckResult` um fehlende Qualifikationen erweitern; Abbildung in `WeekScheduleDto` je Zelle, gebündelt und mit Qualifikationsnamen, inkl. Tests.
- T-17-3: Darstellung der fehlenden Qualifikationen als gebündelter Warnhinweis in der Zelle der Wochenansicht, inkl. Web-Tests.

---

### US-18: Freigabe bei fehlender Qualifikation

Als Planende/r möchte ich, dass ein Plan mit fehlender Qualifikation nur freigegeben werden kann, wenn ich das für die Woche ausdrücklich erlaube.

**Akzeptanzkriterien**

1. Gegeben ein Plan ohne Regelverstöße und Rufdienstlücken, aber mit einer fehlenden Qualifikation, und die Einstellung „Unterbesetzung einer Qualifikation erlauben“ ist nicht gesetzt, dann ist die Freigabe nicht möglich, und der Grund nennt die fehlende Qualifikation.
2. Gegeben derselbe Plan mit gesetzter Einstellung, dann kann ich ihn freigeben.
3. Gegeben ein Plan mit einem Regelverstoß oder einer Rufdienstlücke, dann ist die Freigabe auch mit gesetzter Einstellung nicht möglich (CR-7).
4. Eine Unterbesetzung der Personalanzahl verhindert die Freigabe weiterhin nicht (US-15 AK 3).
5. Die Einstellung kann je Woche in der Wochenansicht gesetzt und abgewählt werden; sie bleibt nach einem Neustart erhalten und gilt nur für diese Woche.
6. Gegeben ein freigegebener Plan ohne gesetzte Einstellung: Fehlt durch eine Änderung eine Qualifikation (Zuweisungen, Schichttyp, Qualifikationen einer Person), dann verliert der Plan die Freigabe (CR-8). Das gilt auch für wochenübergreifende Wirkungen (alle freigegebenen Pläne werden neu bewertet, E-6).
7. Gegeben ein freigegebener Plan mit fehlender Qualifikation und gesetzter Einstellung: Wird die Einstellung abgewählt, dann verliert der Plan die Freigabe (CR-8).
8. Verliert ein Plan die Freigabe, dann bleibt die Einstellung gesetzt; die Freigabe wird nur durch eine erneute manuelle Freigabe wiederhergestellt (R-1, CR-7).
9. Beim Anwendungsstart werden freigegebene Pläne auch auf fehlende Qualifikationen neu geprüft (R-2).

**Tasks**

- T-18-1: `WeekPlan` um die Einstellung „Unterbesetzung einer Qualifikation erlauben“ erweitern; Freigabebedingung und automatischen Statusverlust anpassen (neuer Fehlercode für fehlende Qualifikation), inkl. Tests.
- T-18-2: Anwendungsfall „Einstellung setzen/abwählen“ (legt den Plan-Datensatz bei Bedarf an, mit Neubewertung), `ApprovalService` anpassen, Neubewertung auch nach Änderungen an Mitarbeitenden (`EmployeeService`), Persistenz (EF-Konfiguration, Migration), inkl. Tests.
- T-18-3: Wochenansicht: Checkbox mit Formular beim Freigabestatus, Begründung bei gesperrter Freigabe wegen fehlender Qualifikation, deutsche Texte, inkl. Web-Tests.

---

### 6.3 Rückverfolgbarkeit

| Change Request | Stories |
|---|---|
| 1 Zweck und Kontext | US-16 |
| 2 Funktionale Anforderung | US-16 |
| 2.1 Prüfung und Anzeige | US-17 |
| 2.3 Auswirkung auf die Planfreigabe | US-18 |
| 3 Abgrenzung | CR-5, CR-7, CR-9 |

### 6.4 Reihenfolge

T-16-1 → T-16-2 → T-16-3 → T-16-4 → T-17-1 → T-17-2 → T-17-3 → T-18-1 → T-18-2 → T-18-3
