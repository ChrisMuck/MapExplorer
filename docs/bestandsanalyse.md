# Bestandsanalyse: Was vom bisherigen Projekt zum Kernkonzept passt

Status: **Stand 6. Dezember 2026, Branch `concept/kernkonzept`. Die Entscheidungen in Abschnitt 4
hat der Owner getroffen; die Reihenfolge in Abschnitt 5 ist ein Vorschlag.**
Grundlage: `kernkonzept.md` und der Code in `src/`, `UnityHexMapView/Assets/` und
`UnityHexMapView/Assets/StreamingAssets/GameData/`.

Dieses Dokument vergleicht den vorhandenen Code mit dem Kernkonzept. Es sagt pro Bereich, was
bleiben kann, was angepasst werden muss, was neu ist und was zurückgestellt wird. Es ändert nichts am
Code.

---

## 1. Kurzfazit

Der größte Teil des Bestands passt. Die Schichten (Core, App, Unity), die Befehle, die JSON-Kataloge
mit Validierung, der Generator, die Orte mit Zuständen und Effekten, die Fraktionen, das Wissen, die
verzögerten Folgen, die Szenentexte und der Basis-Bildschirm sind tragfähig. In den Unity-Skripten
habe ich keine Spielregeln gefunden.

Vier Umbauten sind nötig:

1. **Kein Scheitern durch Pech.** Ortsaktionen, Kundschafter und Folgen würfeln heute Ergebnisse.
   Künftig entscheiden Wissen, Rollen, Ruf und die Entscheidungen des Spielers; Gefahren wie Wetter
   sind erkennbarer Teil der Welt.
2. **Ausblenden statt Sperren.** Fehlt eine Rolle oder ein Wissen, wird eine Option heute gesperrt
   angezeigt. Künftig erscheint sie nicht, und Rollen lösen Hinweise im Szenentext aus.
3. **Reisen zu einem Ziel.** Heute geht die Expedition Feld für Feld mit Bewegungspunkten. Künftig
   wählt man ein Ziel, und die Reise läuft über mehrere Tage, mit denselben Tagesabläufen wie bisher.
4. **Neue Inhaltsarten.** Geheimnisse als Netz, Begegnungen, Fundorte mit Fundstücken, ein Hauptziel
   mit Schlüsseln und Ruf-Schwellen gibt es noch nicht.

Dazu kommt das **Speichern**, das bisher fehlt.

## 2. Übersicht

| Bereich | Bestand | Einordnung |
| --- | --- | --- |
| Architektur, Befehle, Tests | `Game.Core`, `Game.App`, Unity-Schicht, Befehle, `tests/Game.Tests` | **passt** |
| JSON-Kataloge, Validierung, Texte | `GameData/`, Manifest, `CrossSystemContentValidator`, `textId` und Lokalisierung | **passt** |
| Orte: Archetyp, Variante, Modifier, Zustände, Effekte | `LocationInteractionDefinitions.cs`, `Locations/*.json` | **passt**, Voraussetzungen und Ergebnisse **anpassen** |
| Ergebnistabellen mit Zufall, Risikostufen | `LocationOutcomeTable.cs`, `LocationInteractionService.ResolveOutcome`, `outcome-tables.json` | **umbauen** |
| Szenentexte | `SceneDescriptionResolver`, `Scenes/*.json` | **passt**, Bedingungen **ergänzen** |
| Wissen, Beweise, Ortswissen | `KnowledgeState`, `EvidenceState`, `evidence-definitions.json` | **passt**, offene Fragen **neu** |
| Fraktionen | `FactionState`, Reaktions- und Gebietsregeln, Vertreter, Angebote | **passt**, Ruf-Stufen **neu** |
| Verzögerte Folgen, Welt-Auslöser | `WorldPhaseService`, `WorldStageEffectResolver`, `consequence-definitions.json` | **passt** |
| Expedition und Reise | `ExpeditionState`, `MoveExpeditionCommand`, `MovementCostService`, `EndDayCommand` | **anpassen** |
| Gruppe, Rollen, Basis | `BaseRosterState`, `ExpeditionReadiness`, `StartNewExpeditionCommand`, Basisaktionen, Auswertung | **passt**, Details **anpassen** |
| Kundschafter-Missionen | `SendScoutMissionCommand`, `ScoutMissionResolutionService`, `Scouting/*.json` | **passt**, Abwesenheit und Regeln **anpassen** |
| Funde und Auswertung | `FieldFindingState`, `EvaluationQueueState`, `finding-tables.json` | **passt**, Fundstücke für Fraktionen **neu** |
| Generator | `src/WorldGen`, `location-placement.json`, Siedlungen, `WorldGenBridge` | **passt**, Platzierung von Geheimnissen **neu** |
| Geheimnisse, Begegnungen, Hauptziel | – | **neu** |
| Speichern | nur `WorldRuntimeSnapshot` und `KnowledgeRuntimeSnapshot` | **fehlt** |
| Unity-Karte | Low-Poly-Renderer, Visual-Resolver, Ortsgalerie | **passt**, Bedienung **anpassen** |
| Unity-Bildschirme | `ExpeditionScreenController`, `BaseCampScreenController` | **passt** im Aufbau, Inhalte **anpassen** |
| Tutorial | `TutorialGameFactory`, `tutorial-campaign.json`, Tutorial-Karte | **anpassen**: wird zur Halven-Kette |
| Simulationsrunner | Konsole, WPF, `SimulationBatchRunner` | **passt**, gut für Balancing |
| Dokumente | `AGENTS.md`, `CLAUDE.md`, `README.md`, alte Konzepte | **veraltet** |

## 3. Bereiche im Einzelnen

### 3.1 Architektur, Daten, Tests: passt

- Die Trennung in `Game.Core` (Regeln und Zustand), `Game.App` (Befehle, Daten laden) und Unity
  (Darstellung) entspricht dem Konzept. Die Unity-Skripte rufen Befehle auf; direkte Änderungen am
  Spielzustand habe ich dort nicht gefunden.
- Alle Inhalte liegen als JSON mit Manifest, Schema-Versionen und Validierung vor. Texte sind über
  `textId` von den Regeln getrennt, Deutsch ist Standard.
- Es gibt einen großen Testbestand (`tests/Game.Tests`, eigener Test-Runner) und deterministische
  Zufallsquellen. Beides hilft beim Umbau.

### 3.2 Orte und Aktionen: passt, Voraussetzungen und Ergebnisse anpassen

**Was passt:** Das Ortsmodell aus Archetyp, Variante, Modifiern, Zustandskanälen, Aktionen und
Effekten. Die Effekte decken fast alles ab, was die Beispielkette braucht: Zustand ändern, Projekte,
Vorräte, Moral, Verletzung, Vertrauen, Zorn, Furcht, Fraktionsgedächtnis, Beweise, Funde,
Welt-Auslöser und verzögerte Folgen.

**Was anzupassen ist:**

| Heute | Künftig |
| --- | --- |
| Eine nicht erfüllte Voraussetzung sperrt die Option und zeigt einen Grund (`FirstUnmetRequirement`). Es gibt bereits `HiddenUntilSupported`, aber auch dann wird die Option gezeigt („Noch nicht verfügbar.“). | Rollen- und Wissensvoraussetzungen **blenden die Option aus**. Gesperrt mit Grund nur bei Kosten (zu wenig Vorräte, Medizin) und bei Ruf-Schwellen (Abschnitt 3.5). |
| Voraussetzungsarten: Zustand, Modifier, Rolle, Position, Anker. | Zusätzlich: **Wissen bekannt** (Beweis- oder Wissens-ID), **Ruf mindestens**, **Merker gesetzt**, **Gegenstand dabei**. |
| Keine Rückmeldung, welches Wissen eine Option freigeschaltet hat. | Die Option nennt das Wissen („Weil ihr wisst: …“). Das ergibt sich aus der Wissens-Voraussetzung. |
| Das Ergebnis wird aus einer Tabelle nach Risikostufe gewürfelt (`ResolveOutcome`, `RollTier`). Auch die Rettung bei Verletzungen ist ein Wurf (`RollRecovery`). | Eine Aktion hat ein **festes Ergebnis**. Unterschiedliche Ausgänge entstehen durch unterschiedliche Aktionen mit unterschiedlichen Voraussetzungen (plump, respektvoll, klug), wie im Prototyp. Ob jemand verletzt wird, hängt von Rollen ab (Soldaten decken, Sanitäter versorgt). |
| Risikostufe und Einschätzungssicherheit werden in der Oberfläche als Pille gezeigt. | Entfällt an Orten. Gefahr zeigt sich über Szenentext und Bemerkungen der Mitglieder. |

Zufall entscheidet auch auf Reisen nicht (Kernkonzept 3.2, Owner-Entscheidung vom 6. Dezember 2026:
„Eine Expedition scheitert nie durch Pech, nur durch Entscheidungen“). Reisegefahren werden zu
erkennbaren Zuständen der Welt mit festen Folgen (Abschnitt 3.6).

**Stand Schritt 1 (Branch `rebuild/regeln-statt-wuerfel`):** Ortsaktionen und Rettung sind fest;
Voraussetzungen „Wissen bekannt“ und „Gegenstand dabei“ gibt es; fehlende Rollen, fehlendes Wissen,
fehlende Gegenstände, unpassende Zustände und erledigte Aktionen blenden Optionen aus. „Ruf mindestens“
folgt mit den Ruf-Stufen (Schritt 5), „Merker gesetzt“ mit dem Geheimnis-Format (Schritt 7).

Weitere Zufallsstellen außerhalb der Ortsaktionen, die nach Kernkonzept 3.2 alle wegfallen müssen:

- Kundschafter-Missionen würfeln ihren Ausgang (`ScoutMissionResolutionService`); das wird in
  Schritt 4 auf Regeln umgestellt.
- Verzweigungen verzögerter Folgen werden gewichtet ausgewählt (`ConsequenceDefinition.SelectBranch`).
  Sie müssen von Bedingungen abhängen, etwa davon, was die Expedition getan hat.
- Fundtabellen ziehen Funde (`LocationFindingAcquisitionService`); das wird mit den Fundorten neu
  geregelt (Schritt 6): Was wo liegt, legt die Welterzeugung fest.
- Dauer und Ertrag der Auswertung liegen in einer Spanne (`FindingAnalysisHandoffService`). Das wird
  ein fester Wert pro Fund.

### 3.3 Szenentexte: passt, Bedingungen ergänzen

Der Szenentext-Baukasten (`SceneDescriptionResolver`, Fragmente mit Bedingungen, Gruppen, Prioritäten,
Lokalisierung) ist genau das richtige Werkzeug, damit Rollen Gelegenheiten bemerken. Es fehlen nur
Bedingungen:

- **Rolle anwesend** (z. B. Sanitäter): erzeugt „Jorek hört Husten aus der Hütte“.
- **Wissen bekannt**, **Ruf mindestens**, **Merker gesetzt**: für Texte, die sich nach früheren Taten
  ändern („So war es auch nach Brenn.“).
- **Fraktion-Kontaktstatus** gibt es schon; er wird durch Ruf ergänzt oder ersetzt.

Wichtig ist die Verbindung: Ein Fragment, das eine Gelegenheit bemerkt, und die Aktion, die sie nutzt,
brauchen dieselbe Voraussetzung. Das sollte der Validator prüfen.

**Stand Schritt 2 (Branch `rebuild/rollen-bemerken`):** Ortsszenen kennen die Bedingungen „Rolle
anwesend“ (`rolePresentAny`), „Rolle fehlt“ (`roleAbsentAll`) und „Wissen bekannt“
(`knowledgeKnownAny`), dazu den Platzhalter `{noticer}` für das Mitglied, das etwas bemerkt, und die
Textgruppe `notice` als letzten Absatz. Ein Fragment kann mit `announcesActionId` die Aktion nennen,
die es ankündigt; der Validator prüft, dass sie existiert und dieselbe Rolle oder dasselbe Wissen
verlangt. Erster Inhalt: die kaputte Brücke im Tutorial mit einem Text für die Ingenieurin und einem
für ihr Fehlen. Kontakt-, Kundschafter- und Basisszenen nutzen die neuen Bedingungen noch nicht.

### 3.4 Wissen: passt, offene Fragen neu

- `KnowledgeState` trennt Wissen von Weltwahrheit und Spielernotizen, wie gefordert.
- **Beweise** (`EvidenceState` mit ID, Spielertext und Wissensstufe) eignen sich als die benannten
  Wissensstücke aus dem Prototyp (W1 bis W16). Sie können direkt als Voraussetzung dienen.
- Kartenwissen pro Feld (vier Stufen) bleibt für den Nebel auf der Hexkarte. Für Orte reicht
  bekannt, unbekannt (nur Hinweis) und gesperrt.
- **Neu:** eine Liste offener Fragen, die durch Spuren entstehen und durch Wissen beantwortet werden.
  Das ersetzt ein Questlog.
- **Spuren:** Heute gibt es Hinweise (`ScoutLeadState`) nur aus Kundschafter-Missionen. Künftig sind
  Spuren ein allgemeiner Effekt: „Ort X wird bekannt“, ausgelöst durch Gespräche, Funde, Auswertung.

### 3.5 Fraktionen und Ruf: passt im Kern, Ruf-Stufen neu

**Was passt:** Vertrauen, Zorn und Furcht, Kontaktstatus, Gedächtnis, Reaktionsregeln,
Gebietseintritt, Vertreter als benannte Personen, Angebote. Die Grenzwächter-, Küstenvolk- und
Grauen-Logik der Beispielkette lässt sich darauf abbilden.

**Was neu ist:**

- **Ruf-Stufen** (feindlich, fremd, geduldet, willkommen, befreundet) mit Schwellen für Gespräch und
  Handel, als Daten pro Fraktion („redet mit Fremden nicht“, „zeigt sich erst ab geduldet“).
- Angebote verlangen heute einen Kontaktstatus und kosten Wissenspunkte
  (`offers.json`: `requiresContactStatusAny`, `knowledgePointCost`). Künftig verlangen sie eine
  Ruf-Stufe; Verpflegung gibt es gegen Tauschwaren oder ohne Kosten.
- Fundstücke zurückgeben als Weg zu Ruf (Abschnitt 3.9).

**Zu entscheiden:** ob Ruf ein eigener Wert ist oder aus Vertrauen und Zorn berechnet wird
(Abschnitt 4).

### 3.6 Expedition und Reise: anpassen

| Heute | Künftig |
| --- | --- |
| `MoveExpeditionCommand` erlaubt nur Schritte auf ein Nachbarfeld, mit Bewegungspunkten pro Tag. | Ein neuer Reisebefehl: Ziel wählen, Weg über bekannte Felder berechnen, Reisedauer in Tagen anzeigen. Die Reise läuft Tag für Tag mit dem bestehenden Tagesablauf (Gebietseintritt, Weltphase, Folgen) und hält bei Ereignissen an. |
| `MovementCostService` liefert Geländekosten pro Feld. | **bleibt**: Aus den Feldkosten und der Tagesleistung ergeben sich die Reisetage. |
| Sperren an Kanten (`IsBlockedByEdgeLocation`, Schluchten, Brücken). | **bleibt**: Das sind die gesperrten Wege aus dem Konzept. |
| `EndDayCommand` verbraucht 2 Vorräte pro Tag, unabhängig von der Gruppengröße. Sind die Vorräte aufgebraucht, ist die Expedition verloren. | 1 Vorrat pro Tag (in Daten einstellbar). Ohne Vorräte **hungert** die Expedition: Mitglieder werden geschwächt, die Moral sinkt. Kein sofortiger Verlust. |
| Bewegungspunkte sichtbar und als Kosten für Aktionen. | Bewegungspunkte nur noch intern für die Tagesleistung. Aktionen kosten Tage oder nichts. |
| Keine Reisegefahren als Teil der Welt. | **Neu:** Wetterlagen und gefährliche Wege als Weltzustand, bei der Welterzeugung festgelegt und mit der Zeit fortgeschrieben, erkennbar durch Kundschafter, Einwohner und Zeichen. Die Reisevorschau nennt bekannte Gefahren und ihre festen Folgen. |

Der Hexkarten-Unterbau bleibt; nur die Bedienung wechselt von Feldschritten zu Zielreisen.

**Stand Schritt 3a (Branch `rebuild/reise-zum-ziel`):** `TravelRoutePlanner` (Core) sucht den
günstigsten Weg über bekannte Felder und beachtet gesperrte Kanten (`WorldPassability`, jetzt von
Einzelschritt und Reise gemeinsam genutzt). `TravelToCommand` zeigt vorab Weg, Tage und Vorräte und
reist Schritt für Schritt über `MoveExpeditionCommand` und `EndDayCommand`; die Reise hält am Ziel,
an einem Ort auf dem Weg, bei neuen Ereignissen, Kundschafter-Rückkehr und Hunger. Das Tagesende
verbraucht 1 Vorrat pro Tag; reichen die Vorräte nicht, sinkt die Stimmung und ein Mitglied wird
geschwächt (Träger zuerst), die Expedition bleibt aktiv. Offen für Schritt 3b: Wetter und gefährliche
Wege als erkennbare Gefahren in der Reisevorschau. Die Oberfläche nutzt den Reisebefehl noch nicht.

### 3.7 Gruppe, Rollen, Basis: passt, Details anpassen

**Was passt:**

- Die sechs Rollen in `ExpeditionMemberRole` (Kundschafter, Wache, Träger, Sanitäter, Gelehrte,
  Ingenieur) sind genau die Rollen des Prototyps.
- `BaseRosterState` mit verfügbaren und verletzten Mitgliedern, Rekrutieren, Rückkehr in die Basis.
- `ExpeditionReadiness` berechnet schon Tragkraft, Ladung und Verpflegungstage.
- `StartNewExpeditionCommand` prüft Überladung.
- Basisaktionen: heilen, rekrutieren, Ingenieur anfordern. Auswertungswarteschlange, Ausbauten,
  Archiv.

**Was anzupassen ist:**

- **Plätze in der Gruppe** als feste Grenze (anfangs 5, durch Ausbau mehr).
- **Tragkraft** nach der Regel des Prototyps (1 pro Person, 4 pro Träger), einstellbar in Daten.
- **Auffüllen** von Vorräten und Medizin als einfache Aktion.
- **Verletzte** können erst nach Pflege wieder mit; die Pflege kostet Basistage.
- **Wissenspunkte** knapper halten (Balancing).

**Zu entscheiden:** Heute gibt es neben benannten Mitgliedern auch unbenannte Unterstützungseinheiten
(`BaseUnitState`, Träger und Soldaten). Im Prototyp waren alle benannt.

### 3.8 Kundschafter-Missionen: passt, anpassen

Der Owner hat entschieden, die Kundschafter-Missionen zu behalten (Kernkonzept, Abschnitt 6.3). Das
System mit Richtung, Dauer, Schwerpunkt, Verhalten, Rückkehrszenen, Überfälligkeit, Hinweisen und
Entdeckung durch Fraktionen ist fertig und getestet.

Anzupassen:

- **Aussenden auch aus der Basis**, nicht nur von der Expedition. Wer aus der Basis schickt, kann
  warten (Basistage vergehen) oder ohne den Kundschafter aufbrechen.
- **Abwesenheit wirkt:** Ein ausgesandter Kundschafter fehlt in der Gruppe. Seine Rolle zählt nicht
  für Voraussetzungen und Szenentexte, bis er zurück ist.
- **Ergebnisse nach Regeln, ganz ohne Zufall:** Was Kundschafter erleben, folgt den Regeln der Völker
  (Grenzwächter stellen sie, die Grauen meiden sie), den Gefahren in ihrer Richtung (angekündigtes
  Wetter, gefährliche Wege) und dem gewählten Verhalten. Heute würfelt
  `ScoutMissionResolutionService` den Ausgang.
- **Berichte machen Orte bekannt:** Kundschafter tragen Orte als Hinweis oder mit Namen ein und
  liefern Wissen, nicht nur Kartenfelder.

### 3.9 Funde und Auswertung: passt, Fundstücke neu

**Was passt:** Funde im Feld, Auswertung in der Basis über Zeit, Erkenntnisse im Archiv.

**Was neu oder anzupassen ist:**

- **Fundstücke mit Besitzer** (Fraktion oder niemand), Ruf-Wert und Wissenspunkt-Wert.
- Befehle: **zurückgeben** (Ruf), **dem Archiv übergeben** (Wissenspunkte), **vorzeigen** (Herkunft
  erfahren), **Herkunft bestimmen** in der Basis.
- Fundtabellen ziehen heute zufällig (`RollFindingTable`, deterministisch über die Welt). Für Fundorte
  legt künftig der Generator beim Erzeugen der Welt fest, was wo liegt.

### 3.10 Verzögerte Folgen: passt

Welt-Auslöser, geplante Folgen und Weltphasen-Effekte sind genau der Mechanismus für „die Welt
verändert sich mit der Zeit“ (der Fischer stirbt, der Turm verfällt) und für Folgen, die später
zurückkommen. Neu ist nur, dass Folgen sich beim Wiedersehen ausdrücklich auf ihre Ursache beziehen;
das lösen Szenentexte mit Merker-Bedingungen.

### 3.11 Generator: passt, Platzierung von Geheimnissen neu

**Was passt:** `src/WorldGen` ist deterministisch, eigenständig und datengetrieben
(`location-placement.json` mit Gruppen, Kandidaten, Bewertungen, Varianten). Siedlungen,
Fraktionsgebiete und Straßen werden schon erzeugt; die Brücke in den Spielzustand ist vorhanden.

**Was neu ist:**

- **Platzierung eines Geheimnisses als Gruppe:** Die Orte einer Kette haben Bedingungen zueinander
  („Höhle nahe dem Fischerdorf an der Küste“, „Lager flussaufwärts davon“, „Brücke über die Schlucht im
  Gebiet der Grenzwächter“). Heute platziert der Generator jeden Ort einzeln.
- **Auswahl** einer Teilmenge von Geheimnissen aus der Bibliothek pro Welt.
- **Fundorte** mit Fundstücken, mit mindestens einem Fundstück pro Fraktion.
- **Hauptziel-Ort.**

### 3.12 Neue Inhaltsarten

Als neue JSON-Dokumente mit Validierung:

| Inhaltsart | Inhalt |
| --- | --- |
| Geheimnis | Orte mit Platzbedingungen, Wissensstücke, Spuren zwischen den Orten, Schlüssel für das Hauptziel |
| Begegnung | ein bis zwei Orte, Optionen, Folgen |
| Fundort-Vorlage und Fundstück | Ortstyp, benötigte Rolle, Fundstück mit Besitzer und Werten |
| Hauptziel | Schlüssel, nötige Anzahl, Enden |
| Ruf-Regeln | Stufen und Schwellen pro Fraktion |

Der Validator kann die Regeln aus dem Kernkonzept prüfen: jede Erkenntnis an mindestens zwei Stellen,
jeder Ort mit mindestens zwei Spuren, jeder Schlüssel aus einem anderen Geheimnis, jede bemerkte
Gelegenheit mit passender Aktion.

### 3.13 Speichern: fehlt

Es gibt Momentaufnahmen für Welt und Wissen mit Roundtrip-Tests, aber kein Speichern und Laden des
ganzen Spielstands. Nötig ist mindestens: Speichern in der Basis und ein automatischer Stand nach jeder
abgeschlossenen Handlung. Das ist eine eigene, sorgfältig zu prüfende Arbeit (Spielstandformat).

### 3.14 Unity: Karte und Bildschirme

**Karte (passt, Bedienung anpassen):** Der Low-Poly-Renderer, der Visual-Resolver aus Daten und die
Ortsgalerie bleiben. Anzupassen:

- Orte erscheinen nur, wenn sie bekannt sind; Nachbarorte besuchter Orte als unbekannt mit Hinweis.
- Reisen per Klick auf ein Ziel, mit Vorschau von Weg und Tagen, statt Feldschritten.
- Gesperrte Wege sichtbar machen.

**Expeditionsbildschirm (`ExpeditionScreenController`):** Der Aufbau mit Karte und Panels bleibt.
Anzupassen:

- Optionsliste: nicht erfüllte Rollen- und Wissensvoraussetzungen ausblenden, Wissenshinweis zeigen,
  Risikopillen entfernen.
- Neue Panels: Ruf, Hauptziel mit gefundenen Schlüsseln, offene Fragen.
- Rückschau am Ende mit „Was ihr verpasst habt“.

**Basis-Bildschirm (`BaseCampScreenController`):** Die Reiter (Team, Aufbruch, Basis, Wissen,
Fraktionen, Archiv) passen gut. Anzupassen: Platzanzeige, Tragkraft, Auffüllen, Fundstücke übergeben
oder behalten.

**Risiko:** `UnityHexMapView.cs` hat rund 4700 Zeilen und steuert einen großen Teil des Ablaufs,
auch die Kundschafter-Missionen. Der Umbau der Reise wird dort am aufwendigsten. Vor dem Umbau sollte
geprüft werden, ob die Datei aufgeteilt werden muss.

### 3.15 Tutorial

Die Tutorial-Kampagne mit fester Karte und gestaffelten Entdeckungen wird zur Halven-Kette als erstes
Geheimnis. Die feste Tutorial-Welt bleibt als reproduzierbare Testwelt nützlich.

### 3.16 Dokumente: bereinigt

Alle Konzepte sind seit dem 6. Dezember 2026 im Kernkonzept zusammengeführt; die alten Dokumente liegen
unter `docs/archiv/`. `AGENTS.md`, `CLAUDE.md` und `README.md` verweisen nur noch auf das Kernkonzept
und diese Analyse.

## 4. Entscheidungen vor dem Umbau

Der Owner hat am 6. Dezember 2026 die Empfehlungen übernommen, mit einer Ausnahme: Die
Kundschafter-Missionen bleiben. Offen ist nur die Frage nach benannten Trägern und Soldaten; sie
blockiert die ersten Schritte nicht.

| Frage | Entscheidung |
| --- | --- |
| Ruf als eigener Wert oder aus Vertrauen und Zorn berechnet? | **berechnet**: Effekte ändern weiter Vertrauen, Zorn, Furcht; die Ruf-Stufe ergibt sich daraus. So bleiben Daten und Reaktionsregeln gültig. |
| Zufall im Spiel? | **keiner** (verschärft am 6. Dezember 2026): Eine Expedition scheitert nie durch Pech, nur durch Entscheidungen. Auch Reisen und Kundschafter folgen Regeln; Gefahren sind erkennbarer Teil der Welt. Zufall nur bei der Welterzeugung. |
| Kundschafter-Missionen im Vertical Slice? | **behalten** (geändert am 6. Dezember 2026): Wer ausgesandt ist, fehlt in der Gruppe; dafür bringt er Wissen über die Welt mit (Abschnitt 3.8) |
| Träger und Soldaten benannt oder als Einheiten? | **offen**: benannt passt zu „Rollen bemerken“, Einheiten sind einfacher zu verwalten |
| Reisen per Ziel oder per Feld? | **per Ziel**, als Mehrtagesreise mit Anhalten bei Ereignissen |
| Wie Geheimnisse geschrieben werden | **JSON mit Validator**; ein Werkzeug später |

## 5. Vorgeschlagene Reihenfolge

Jeder Schritt ist für sich testbar und lässt das Spiel lauffähig.

1. **Regeln statt Würfel:** neue Voraussetzungsarten (Wissen, Ruf, Merker, Gegenstand), Ausblenden
   statt Sperren, feste Ergebnisse für Ortsaktionen. Betrifft vor allem
   `LocationInteractionService` und die Ortsdaten.
2. **Rollen bemerken:** neue Bedingungen für Szenenfragmente, Validator-Regel für die Verbindung zur
   Aktion.
3. **Reise zum Ziel:** neuer Reisebefehl über den bestehenden Tagesablauf, Hunger statt Verlust,
   Gefahren auf Wegen (Wetter, gefährliche Wege) als erkennbarer Weltzustand mit festen Folgen.
4. **Kundschafter anpassen:** Aussenden aus der Basis, Abwesenheit in der Gruppe, Ergebnisse nach
   Regeln, Orte als Spuren.
5. **Ruf-Stufen:** Berechnung, Schwellen in den Fraktionsdaten, Angebote umstellen.
6. **Fundorte und Fundstücke:** Generator, Rückgabe, Archiv.
7. **Geheimnis-Format:** Halven-Kette und Moor-Geheimnis als Daten, Platzierung als Gruppe.
8. **Hauptziel und Rückschau.**
9. **Oberfläche:** Optionsliste, Panels, Kartenbedienung, Basis-Bildschirm.
10. **Speichern.**

Die Schritte 1 bis 5 betreffen bestehende Kernsysteme und Datenformate; nach `CLAUDE.md` braucht
jeder davon eine Owner-Prüfung, bevor er gemergt wird.
