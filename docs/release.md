# CI/CD und Release

Pipeline: `.github/workflows/ci.yml` (GitHub Actions). Sie setzt die Qualitätsvorgaben aus `docs/coding_guidelines.md`, Abschnitt 8, durch und erzeugt bei einem Versionstag ein Release-Artefakt.

## 1. Auslöser

| Ereignis | Ablauf |
|---|---|
| Push auf `main`, Pull Request auf `main` | Job `quality` |
| Push eines Tags `v*.*.*` (z. B. `v1.2.3`) | Job `quality`, danach Job `release` |

## 2. Werkzeugversionen

- .NET SDK: festgelegt in `global.json` (11.0.100, `rollForward: latestPatch`). Lokal und in der Pipeline gilt dasselbe SDK und damit derselbe Analyzer-Regelsatz. Zielframework bleibt `net10.0`.
- Node.js 22 für den Tailwind-CLI-Build. Der Build ruft `npm ci` selbst auf (`DutyRoster.Web.csproj`).

## 3. Job `quality` (ubuntu-latest)

Jeder Schritt bricht die Pipeline bei einem Verstoß ab.

| Schritt | Prüfung | Schwelle |
|---|---|---|
| Build und Analyse | `dotnet build DutyRoster.slnx -c Release -warnaserror`. Die Analyzer (Recommended, Stilregeln IDExxxx, CA1502, CA1505 mit Schwellen aus `CodeMetricsConfig.txt`) laufen im Build. | 0 Fehler, 0 Warnungen |
| Tests | `dotnet test` je Testprojekt mit Coverlet (`XPlat Code Coverage`) | alle grün |
| Coverage | `scripts/Test-Coverage.ps1` wertet den Cobertura-Bericht aus | Zeilenabdeckung ≥ 80 % |

Messung der Zeilenabdeckung: je Assembly getrennt und nur mit dem eigenen Testprojekt, also `DutyRoster.Domain` mit `DutyRoster.Domain.Tests` und `DutyRoster.Application` mit `DutyRoster.Application.Tests`. Die Testergebnisse werden als Workflow-Artefakt `test-results` abgelegt.

Lokal prüfen (aus dem Repository-Wurzelverzeichnis):

```powershell
dotnet build DutyRoster.slnx -c Release -warnaserror
dotnet test tests/DutyRoster.Domain.Tests/DutyRoster.Domain.Tests.csproj -c Release --no-build --collect "XPlat Code Coverage" --results-directory TestResults/DutyRoster.Domain.Tests
./scripts/Test-Coverage.ps1 -ResultsDirectory TestResults/DutyRoster.Domain.Tests -Assembly DutyRoster.Domain -Threshold 80
```

Für Application gilt dasselbe mit den entsprechenden Namen. Vor einer erneuten Messung `TestResults/` löschen, da das Skript genau einen Bericht je Verzeichnis erwartet.

## 4. Job `release` (windows-latest)

1. Die Version ist der Tag ohne führendes `v` und wird mit `-p:Version` in die Assemblies geschrieben.
2. `dotnet publish` der Webanwendung: self-contained für `win-x64`, also ohne installiertes .NET lauffähig, mit `-warnaserror`.
3. Das Ergebnis wird als `DutyRoster-<Version>-win-x64.zip` gepackt.
4. Der Smoke-Test `scripts/Test-ReleaseArtifact.ps1` entpackt das ZIP in ein leeres Verzeichnis und startet die Anwendung daraus (Umgebung Production). Geprüft werden:
   - die Startseite antwortet,
   - die Schichttypenliste zeigt den Rufdienst, d. h. die Datenbank wurde über die Migrationen angelegt,
   - `site.css` (Tailwind) und `alpine.min.js` werden mit Inhalt ausgeliefert,
   - `App_Data/DutyRoster.db` wurde angelegt.
5. Das ZIP wird als Workflow-Artefakt hochgeladen und an das GitHub-Release zum Tag angehängt. Gibt es zum Tag noch kein Release, legt die Pipeline es an und erzeugt die Release-Notizen aus den Commits. Besteht es bereits, z. B. weil es auf GitHub angelegt wurde, hängt sie nur das ZIP an; ein gleichnamiges ZIP wird ersetzt.

Ein Release wird nur erstellt, wenn `quality` und der Smoke-Test erfolgreich sind.

## 5. Release erstellen

Entweder per Tag:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

oder auf GitHub über „Draft a new release“ mit einem neuen Tag `v*.*.*`. In beiden Fällen startet die Pipeline und hängt das ZIP an das Release an.

## 6. Anwendung aus dem Artefakt betreiben

1. ZIP in ein beschreibbares Verzeichnis entpacken.
2. `DutyRoster.Web.exe` aus diesem Verzeichnis starten. Das Arbeitsverzeichnis muss das entpackte Verzeichnis sein, weil sich `wwwroot` und der relative Datenbankpfad darauf beziehen.
3. Standardadresse ist `http://localhost:5000`. Eine andere Adresse lässt sich z. B. mit `--urls http://localhost:8080` oder der Umgebungsvariable `ASPNETCORE_URLS` setzen.

Beim ersten Start wird `App_Data/DutyRoster.db` angelegt und migriert. Konfiguration (Verbindungszeichenfolge, Mindestruhezeit, maximale Tagesarbeitszeit) steht in `appsettings.json` im entpackten Verzeichnis. Änderungen wirken nach einem Neustart.

Beim Update auf eine neue Version den Ordner `App_Data/` übernehmen. Die Migrationen werden beim Start angewendet.
