# Change Request: Mindestbesetzung je Qualifikation

## 1. Zweck und Kontext
Der Planende kann je Schicht definieren, ob spezielle Qualifikationen erforderlich sind und wie viele Personen mit dieser Qualifikation erforderlich sind.

## 2. Funktionale Anforderung
Beim Aufruf der Schichttypen kann zusätzlich ausgewählt werden ob pro Qualifikation welche im System gepflegt ist, eine Mindestanzahl an qualifizierten Personen erforderlich ist. 

### 2.1 Prüfung und Anzeige
Im UI muss eine Unterbesetzung einer Qualifikation ebenso dargestellt werden wie eine normale Unterbesetzung. 
Es muss jeweils dargestellt werden, welche Qualifikation nicht besetzt worden ist. Sind mehrere nicht besetzt ist dies entsprechend gebündelt darzustellen.

### 2.3 Auswirkung auf die Planfreigabe
Ein Plan mit Unterbesetzung einer Qualifikation kann nicht freigegeben werden, außer man setzt für diese Woche eine Checkbox mit "Unterbesetzung einer Qualifikation erlauben".

Eine Unterbesetzung der Personalanzahl ist erlaubt, eine Unterbesetzung von Qualifikationen ist nur mit entsprechender Checkbox freigabe möglich.

## 3. Abgrenzung
Rufdienst enthält keine Qualifikationsanforderungen.
"Unterbesetzung einer Qualifikation erlauben": gilt nur für die Unterschreitung einer Qualifikation, nicht für Regelverstöße oder Rufdienstlücken
Keine automatische Planung und keine Vorschläge, welche Person eine fehlende Qualifikation abdecken könnte.