# Anforderungsvorgabe: Dienstplantool

## 1. Zweck und Kontext

Das Dienstplantool unterstützt die Planung von Diensten für ein kleines Team. Planende erstellen Wochenpläne, in denen Mitarbeitenden Schichten und Rufdienst zugewiesen werden. Das System prüft dabei fachliche Regeln und zeigt Verstöße an. Das Tool wird als Webanwendung betrieben.

## 2. Nutzergruppen

Einzige Nutzergruppe sind die Planenden. Sie pflegen Mitarbeitende und Schichttypen, erstellen und prüfen Pläne und geben sie frei. Mitarbeitende sind Datenobjekte, keine Nutzer des Systems.

## 3. Funktionale Anforderungen

### 3.1 Mitarbeitende

Mitarbeitende können angelegt, geändert und aufgelistet werden. Zu jeder Person gehören ein Name und null bis mehrere Qualifikationen. Qualifikationen sind frei benennbar und werden gepflegt.

### 3.2 Schichttypen

Planende definieren Schichttypen mit einem Namen und einem Personalbedarf (Anzahl der Personen, die für diesen Schichttyp benötigt werden).

### 3.3 Dienstplan

Der Dienstplan wird in einer Wochenansicht dargestellt. Planende weisen Mitarbeitenden Schichten zu und können Zuweisungen wieder entfernen.

### 3.4 Regelprüfung

Bei jeder Zuweisung und jeder Änderung prüft das System die Regeln aus Abschnitt 4. Verstöße verhindern die Zuweisung nicht, sondern werden im Plan sichtbar markiert, mit Angabe der betroffenen Person, des Tages und der verletzten Regel. Eine Unterbesetzung (weniger zugewiesene Personen als der Bedarf des Schichttyps) wird ebenfalls angezeigt.

### 3.5 Rufdienst

Der Rufdienst ist ein besonderer Schichttyp. Er gilt ganztägig. Für jeden Kalendertag ist genau eine Person im Rufdienst eingeteilt. Die Person kann am selben Tag zusätzlich eine Arbeitsschicht haben. Für den Rufdienst ist keine bestimmte Qualifikation erforderlich. Der Rufdienst zählt nicht als Arbeitszeit.

### 3.6 Abwesenheiten

Für Mitarbeitende können Abwesenheiten mit einem Zeitraum (von, bis) und einer Art (Urlaub, Krankheit, Sonstiges) erfasst werden. Bestehende Zuweisungen im Zeitraum einer Abwesenheit werden als Regelverstoß markiert.

### 3.7 Planfreigabe

Ein Wochenplan kann freigegeben werden, sobald er keine Regelverstöße und keine Rufdienstlücke enthält. Eine Unterbesetzung verhindert die Freigabe nicht. Der Freigabestatus eines Plans wird angezeigt.

## 4. Fachliche Regeln

Folgende Fälle gelten als Regelverstoß:

1. Doppelbelegung: Eine Person ist gleichzeitig mehreren Arbeitsschichten zugewiesen.
2. Mindestruhezeit: Zwischen zwei Arbeitsschichten derselben Person liegen weniger als 11 Stunden.
3. Maximale Tagesarbeitszeit: Die Arbeitszeit einer Person überschreitet an einem Kalendertag 10 Stunden.
4. Einsatz während Abwesenheit: Eine Person ist während einer erfassten Abwesenheit zugewiesen.
5. Rufdienstlücke: An einem Kalendertag ist niemand im Rufdienst eingeteilt. Sind mehrere Personen eingeteilt, ist das ebenfalls ein Verstoß.

Die Werte für Mindestruhezeit und maximale Tagesarbeitszeit sind frei gewählte Projektparameter und müssen konfigurierbar sein.

## 5. Technische Rahmenbedingungen

- ASP.NET Core mit Razor Pages
- Clean Architecture
- Persistenz mit EF Core und SQLite
- Tests mit xUnit
- Oberfläche mit Tailwind CSS, DaisyUI und AlpineJS, Sprache Deutsch
- Die Code-Richtlinien stehen in docs/coding_guidelines.md.

## 6. Abgrenzung

- Keine Authentifizierung und keine Rechteverwaltung
- Kein Mehrmandantenbetrieb
- Rechtliche Vorgaben (z. B. des Arbeitszeitrechts) werden nicht berücksichtigt
- Keine Schnittstellen zu anderen Systemen, kein Export, keine Benachrichtigungen