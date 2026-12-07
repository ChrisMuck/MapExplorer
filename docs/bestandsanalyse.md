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
3. **Hunger statt Verlust, erkennbare Gefahren.** Die Expedition zieht weiter Feld für Feld (Owner,
   6. Dezember 2026). Ohne Vorräte hungert sie statt verloren zu sein; Wetter und gefährliche Wege
   werden erkennbarer Teil der Welt.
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
kam mit den Ruf-Stufen (Schritt 5), „Merker gesetzt“ und „Merker nicht gesetzt“ mit Schritt 7a.

Zufall darf die Entwicklung der Welt bestimmen, aber nie das Vorankommen der Expedition (Kernkonzept
3.2, präzisiert am 6. Dezember 2026). Weitere Zufallsstellen außerhalb der Ortsaktionen:

- Kundschafter-Missionen hängen ihren Ausgang nur am Verhalten auf (`ScoutMissionResolutionService`); das wird in
  Schritt 4 auf Regeln umgestellt.
- Verzweigungen verzögerter Folgen werden gewichtet ausgewählt (`ConsequenceDefinition.SelectBranch`).
  Das ist Weltentwicklung und darf bleiben, solange die Auswahl aus dem Startwert der Welt kommt und
  die Folgen sich ankündigen, bevor sie die Expedition treffen. Wo eine Verzweigung davon abhängen
  soll, was die Expedition getan hat, wird das als Bedingung ergänzt.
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

**Stand Schritt 7a (Branch `rebuild/merker-spuren`):** Owner-Entscheidungen vom 7. Dezember 2026:
Schritt 7 wird in 7a (Bausteine), 7b (Geheimnis-Format mit Validator und Halven-Kette), 7c (das
Mädchen im Moor) und 7d (Platzierung als Gruppe im Generator) geteilt.

- **Merker** sind Weltwahrheit (`WorldFlagState` in `WorldState`, mit Tag und Quelle). Die Wirkungen
  `SetFlag` und `ClearFlag` setzen und löschen sie; die Voraussetzungen `FlagSetAny` und `FlagNotSet`
  blenden Optionen aus (Grund `FlagMismatch`); Ortsszenen kennen `flagsSetAny` und `flagsNotSetAll`.
- **Spuren** sind Wissen (`KnownLeadState` in `KnowledgeState`): ein Text im Archiv und ein vager
  Kartenbereich wie bei verschollenen Kundschaftern. Der Ort liegt im Bereich, nicht unbedingt in der
  Mitte; der Startwert legt den Versatz fest. Steht die Expedition am Ort oder daneben, ist die Spur
  verfolgt und der Ort bekannt. Wirkung `AddLead`.
- **Offene Fragen** sind Wissen (`OpenQuestionState`). Beantwortet ist eine Frage, sobald die
  Expedition einen der Beweise kennt, die das Geheimnis dafür nennt. Wirkung `RaiseQuestion`.
- Neue optionale Dokumentart `mystery` (Ordner `Mysteries/`) mit Merkern, Fragen und Spuren. Der
  Validator prüft: jeder benutzte Merker, jede Spur und jede Frage ist erklärt; jeder Merker wird von
  einer Wirkung gesetzt; Fragen werden von vorhandenen Beweisen beantwortet; Spuren zeigen auf
  vorhandene Orte. Ohne Geheimnis-Dokument darf kein Inhalt Merker, Spuren oder Fragen benutzen.
- Wissens-Momentaufnahme ist jetzt Schema 6.
- Für 7b entschieden: Ortsoptionen eines Geheimnisses stehen im Geheimnis-Dokument und werden beim
  Laden zu normalen Ortsaktionen. Ein Geheimnis nennt Rollen („Hüter der Höhle“, „Brückenwache“);
  der Generator besetzt sie mit ausgewürfelten Völkern, Texte nutzen Platzhalter. Auf der ersten Insel
  sind die Rollen fest besetzt.

**Stand Schritt 7b (Branch `rebuild/halven-kette`):** Owner-Entscheidungen vom 7. Dezember 2026: erste
Reise A–F, bestehende Tutorial-Orte umbauen, an Geheimnis-Orten nur Geheimnis-Optionen, Gespräche als
Ortsoptionen.

- Ein Geheimnis-Dokument enthält jetzt auch Orte (`places`: Ort, Einstieg ja/nein, Optionen, Szenen),
  Rollen (`roles`: Rolle → Volk) und Wissen (`knowledge`). Beim Laden wird jede Option zu einer
  Ortsaktion mit eigener Ergebnistabelle (eine feste Folge, kein Würfel), jedes Wissen zu einer
  Beweisdefinition und jede Szene zu einem Baustein nur für diesen Ort (`appliesTo.locationIds`).
  Optionen nennen Völker nur über `factionRole`.
- Der Validator prüft zusätzlich: jeder Ort ist ein vorhandener Ort und gehört zu höchstens einem
  Geheimnis; jeder Ort außer einem Einstieg wird von einer Spur erreicht, die eine Wirkung gibt; jedes
  Wissen wird irgendwo gelernt und irgendwo gebraucht (Voraussetzung, Szene oder Antwort auf eine Frage).
- Die Regeln „jeder Ort gibt mindestens zwei Spuren“ und „jedes Wissen an mindestens zwei Stellen“ prüft
  der Validator noch nicht; die erste Reise allein erfüllt sie nicht überall. Kommt mit Schritt 8.
- Neue Wirkungen `Narrate` (nur Text) und `GainSupplies`. Merker-Wirkungen erscheinen nicht im
  Ergebnistext.
- `Mysteries/halven.json`: Orte A–F mit den Optionen der ersten Reise, W1–W10, 16 Merker, 5 Spuren,
  3 offene Fragen. Rollen: Küste → Küstenvolk, Wächter → Grenzwächter.
- Insel: `coastal-landing` ist Halven, `abandoned-camp` das Lager am Grauen Wasser, `border-warning`
  die Pfahlreihe; neu sind `drowned-cave` (Höhle der Ertrunkenen), `stone-bridge-post` (Wachposten an
  der Steinbrücke) und `brenn-descent` (Brenns Abstieg). Das markierte Grab ist weg. Die zerstörte
  Brücke bleibt ein allgemeines Hindernis am alten Weg. Jeder Geheimnis-Ort hat ein eigenes
  Inhaltsprofil mit Namen und Text; Bild und Zustände leihen sich die neuen Orte vorerst von
  vorhandenen Varianten (`sealed-cave`, `border-stones`, `old-ruin`).
- Die leeren Kartenmarker aus dem alten Prototyp (fünf Siedlungen wie „Coastal Outpost“, ein Wachturm,
  eine Mine) sind entfernt; außer der Basis hat jeder Ort der Insel Inhalt. Sprechende Rollen in den
  Halven-Szenen heißen wie das Mitglied der eigenen Gruppe (`{noticer}`), nicht wie im Text-Prototyp.
- Zweite Besuche (Seil, Wenna), die Entscheidung über die Scheibe und das Tor folgen mit Schritt 8,
  ebenso die Fragen, die erst dort beantwortet werden („Wen bewachen sie?“, „Ist das Brenn?“).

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

**Stand Schritt 5 (Branch `rebuild/ruf-stufen`):** Owner-Entscheidungen vom 7. Dezember 2026.

- **Berechnung:** Die Stufe ist Vertrauen minus Zorn: bis −20 feindlich, bis 9 fremd, bis 29
  geduldet, bis 59 willkommen, ab 60 befreundet. Die Grenzen stehen in
  `Factions/reputation-levels.json` (`ReputationRules`, `GameState.ReputationOf`). Furcht zählt
  nicht.
- **Dauerhaft feindlich:** `FactionState.MarkPermanentlyHostile` und die Ortswirkung
  `MakeFactionPermanentlyHostile` halten die Stufe auf „feindlich“, egal wie viel Vertrauen danach
  entsteht.
- **Gespräch:** Jedes Fraktionsprofil legt in `factions.json` fest, ab welcher Stufe es redet
  (`talksFrom`), und optional einen eigenen Ablehnungstext. Aufgeschlossene Völker reden mit
  Fremden; Vorsichtige wie die Grenzwächter und Abwehrende wie die Grauen reden erst ab „geduldet“.
  Mit „feindlich“ redet niemand. Die Haltung im Gespräch (offen, wachsam, angespannt) folgt der
  Stufe. Kontaktszenen bekommen die Merkmale `reputation:…` und `reputation-at-least:…`.
- **Angebote:** `offers.json` verlangt `requiresReputation` statt eines Kontaktstatus;
  `freeFromReputation` macht ein Angebot kostenlos. Verpflegung gibt es ab „willkommen“ gegen
  Wissenspunkte und ab „befreundet“ ohne Kosten; die übrigen Angebote gibt es ab „geduldet“.
  Angebote über der Stufe werden gesperrt mit Grund gezeigt.
- **Orte und Szenen:** Die Voraussetzung `ReputationAtLeast` (Fraktion und Stufe) zeigt eine Option
  gesperrt mit Grund. Die Szenenbedingung `reputationAtLeast` wählt Texte nach dem Ruf.
- **Festgehaltene Kundschafter:** Wer in einem fremden Gebiet verschwindet, ist bei diesem Volk
  festgehalten (`MissingScoutState.HeldByFactionId`). Er stirbt nicht, kommt nicht allein zurück und
  wird an der Stelle nicht gefunden. Im Gespräch erfährt die Expedition davon, und die Markierung
  nennt das Volk. Ein Kundschafter mit Schwerpunkt „Vermisste“ bringt eine Spur zu diesem Volk.
  Ab „geduldet“ gibt das Volk ihn frei (`GameApplication.ReclaimHeldScouts`).
- **Noch offen:**
  - Der Kontaktstatus bleibt für „bekannt, Gerücht, Kontakt“ bestehen. „Open“ und „Hostile“ werden
    nicht mehr ausgewertet.
  - Ruf durch zurückgegebene Fundstücke kommt mit Schritt 6.
  - Oberfläche für Ruf und das Zurückfordern kommt mit Schritt 9.

### 3.6 Expedition und Reise: anpassen

| Heute | Künftig |
| --- | --- |
| `MoveExpeditionCommand` erlaubt nur Schritte auf ein Nachbarfeld, mit Bewegungspunkten pro Tag. | **bleibt**: Die Expedition zieht Feld für Feld, der Spieler wählt den Weg selbst. Keine automatische Wegsuche (Owner-Entscheidung vom 6. Dezember 2026). |
| `MovementCostService` liefert Geländekosten pro Feld. | **bleibt** |
| Sperren an Kanten (`IsBlockedByEdgeLocation`, Schluchten, Brücken). | **bleibt**: Das sind die gesperrten Wege aus dem Konzept. |
| `EndDayCommand` verbraucht 2 Vorräte pro Tag, unabhängig von der Gruppengröße. Sind die Vorräte aufgebraucht, ist die Expedition verloren. | 1 Vorrat pro Tag (in Daten einstellbar). Ohne Vorräte **hungert** die Expedition: Mitglieder werden geschwächt, die Moral sinkt. Kein sofortiger Verlust. |
| Bewegungspunkte sichtbar und als Kosten für Aktionen. | **bleibt** |
| Keine Reisegefahren als Teil der Welt. | **Neu:** Gefährliche Wege als Weltzustand aus der Welterzeugung, Unwetter, die während des Spiels entstehen und weiterziehen, erkennbar durch Sicht, Kundschafter, Einwohner und Zeichen. Wer ein Feld mit bekannter Gefahr betreten will, sieht vorher die festen Folgen. |

**Stand Schritt 3a (Branch `rebuild/reise-zum-ziel`):** Das Tagesende verbraucht 1 Vorrat pro Tag;
reichen die Vorräte nicht, sinkt die Stimmung, ein Mitglied wird geschwächt (Träger zuerst) und ein
Ereignis „Hunger“ entsteht. Die Expedition bleibt aktiv. Eine zunächst gebaute Wegsuche mit
Mehrtagesreise hat der Owner verworfen; die Reise bleibt Feld für Feld.

**Stand Schritt 3b (Branch `rebuild/gefahren`):** Gefahrenarten stehen in
`GameData/World/hazard-definitions.json` (Unwetter, Geröllpass, Fiebersumpf) und werden beim Laden
geprüft. Die Welt hält Gefahren (`WorldState.Hazards`), das Wissen die bemerkten Gefahren
(`KnowledgeState.KnownHazards`); beide stehen in den Laufzeit-Schnappschüssen.

- **Unwetter entstehen während des Spiels** aus dem Startwert der Welt und dem Tag (Owner-Entscheidung
  vom 6. Dezember 2026: fest platzierte Unwetter wirken nicht lebendig). Sie entstehen über passendem
  Gelände, kündigen sich mindestens einen Tag vorher an und ziehen in ihre Windrichtung weiter. Wer
  sie gesehen hat, kann ihren Weg genau vorhersagen. Die Expedition sieht Fronten auf 4 Felder, mit
  Kundschafter auf 6. Die Prüfung der Daten stellt sicher, dass eine Front immer einen Tag vorher
  sichtbar ist.
- **Gefährliche Wege** sind dauerhaft und vom Nachbarfeld aus zu sehen. In erzeugten Welten verteilt
  sie die Erzeugung (nicht an der Basis, ihren Nachbarfeldern und den Orten); die Tutorial-Welt hat
  noch keine.
- Wer ein Feld mit bekannter Gefahr betreten will, bekommt die festen Folgen angezeigt und muss
  bestätigen. Rollen mildern: Ingenieur sichert den Geröllpass (+1 Bewegungspunkt statt −2 Vorräte),
  Sanitäter verhindert das Sumpffieber.
- Wer im Unwetter steht, sitzt fest, bis es weiterzieht; jeder Tag kostet trotzdem einen Vorrat.
- Folgen treten nur für bemerkte Gefahren ein: Die Welt trifft die Expedition nie ohne Vorwarnung.
- WPF-Simulator und Unity bestätigen vorläufig durch einen zweiten Klick auf dasselbe Ziel; die
  eigentliche Oberfläche dafür kommt mit Schritt 9.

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

**Entschieden (7. Dezember 2026):** Träger und Wachen sind benannte Mitglieder und belegen einen Platz.
Die unbenannten Einheiten (`BaseUnitState`, `BaseUnitStockState`) sind entfernt, ebenso Fähigkeiten,
Eigenschaften und Ausrüstung der Mitglieder, die keine Regel nutzte. `ExpeditionReadiness` rechnet
1 Vorrat je Person, 4 je Träger und 1 Vorrat pro Reisetag; Medizin (3 je Expedition, mehr für
Wissenspunkte über `BuyMedicineWithKnowledgeCommand`) zählt nicht zur Tragkraft. Der Kauf von
Vorräten mit Wissenspunkten entfällt. Der Ausbau „Zweites Mannschaftszelt“ gibt einen sechsten Platz.

### 3.8 Kundschafter-Missionen: passt, anpassen

Der Owner hat entschieden, die Kundschafter-Missionen zu behalten (Kernkonzept, Abschnitt 6.3). Das
System mit Richtung, Dauer, Schwerpunkt, Verhalten, Rückkehrszenen, Überfälligkeit, Hinweisen und
Entdeckung durch Fraktionen ist fertig und getestet.

Anzupassen:

- **Aussenden auch aus der Basis**, nicht nur von der Expedition. Wer aus der Basis schickt, kann
  warten (Basistage vergehen) oder ohne den Kundschafter aufbrechen.
- **Abwesenheit wirkt:** Ein ausgesandter Kundschafter fehlt in der Gruppe. Seine Rolle zählt nicht
  für Voraussetzungen und Szenentexte, bis er zurück ist.
- **Gefahren aus der Welt, Ausgang mit Erfahrung und etwas Glück** (Owner-Entscheidung vom
  6. Dezember 2026, Kernkonzept 3.2 und 6.3): Ob ein Kundschafter auf eine Gefahr trifft, folgt aus
  der Welt in seiner Richtung (Unwetter, gefährliche Wege, bewachte Gebiete). Nur dann entscheidet ein
  Zufall aus dem Startwert der Welt, gewichtet nach Erfahrung (Sterne 0 bis 5), Verhalten und Gefahr.
  Heute hängt der Ausgang nur am Verhalten (vorsichtig immer heil, normal immer zu spät, riskant immer
  verletzt).
- **Erfahrung:** Sterne 0 bis 5. Mitglieder sammeln Erfahrung durch Rückkehr und überstandene
  Gefahren; heute ist der Stern ein fester Wert.
- **Berichte machen Orte bekannt:** Kundschafter tragen Orte als Hinweis oder mit Namen ein und
  liefern Wissen, nicht nur Kartenfelder.

**Stand Schritt 4 (Branch `rebuild/kundschafter`):**

- **Sterne 0 bis 5** (`MemberExperience`): Rückkehr von einer Expedition und jede überstandene
  Gefahr bringen je einen Erfahrungspunkt; Sterne gibt es bei 2, 5, 9, 14 und 20 Punkten. Stammliste
  und Expedition reichen Sterne und Erfahrung weiter. Die Tutorial-Mitglieder starten mit 0 bis 2 Sternen.
- **Missionen gehören zum Spielstand** (`GameState.ScoutMissions`), nicht mehr zur Expedition. Ein
  Kundschafter kann aus der Basis aufbrechen; während Basistage vergehen, kehrt er zurück, und sein
  Bericht geht in das gemeinsame Wissen. Ein ausgesandter Kundschafter zählt für Rollen und
  Szenentexte nicht.
- **Ausgang:** Ohne Gefahr auf dem Weg kommt ein Kundschafter pünktlich und heil zurück. Gefahren
  sind Unwetter, gefährliche Wege und fremde Gebiete auf seiner Strecke. Dann entscheidet ein Zufall
  aus dem Startwert der Welt und der Mission, nicht wiederholbar. Gewichtet wird er nach der höchsten
  Sternzahl, dem Verhalten und der Schwere der Gefahr. Die Werte stehen in
  `Scouting/outcome-tables.json` (für 0 und 5 Sterne, dazwischen gleitend), und die Prüfung beim
  Laden stellt sicher: Ein vorsichtiger Kundschafter wird nie verletzt, und verschollen gehen kann
  nur ein riskanter in schwerer Gefahr. Wer ohne Vorsicht ein fremdes Gebiet durchquert, wird dort
  bemerkt.
- **Berichte:** Der Bericht erzählt zuerst, was unterwegs geschah, und zeigt keine
  Zuverlässigkeitszahl mehr. Gefahren auf der Strecke werden bekannt (mit Schwerpunkt „Gefahren“
  2 Felder weit, sonst 1). Erfahrene (ab 3 Sternen), riskante oder nach Ruinen suchende Kundschafter
  nennen Orte mit Namen und tragen sie auf der Karte ein; andere bringen einen Hinweis. Fremde
  Gebiete erscheinen als Spur.
- **Risiko in Worten:** `GameApplication.DescribeScoutRisk` beschreibt vor dem Aussenden die
  Erfahrung, das Verhalten und bekannte Gefahren auf dem Weg, ohne Prozentzahlen.
- **Verschollene** (Owner-Entscheidung vom 7. Dezember 2026):
  - Verschollene Kundschafter bleiben verletzt an der Stelle der Gefahr (`WorldState.MissingScouts`).
  - Das Wissen erhält eine Markierung auf der ungefähren Gegend, 2 Felder um einen Punkt nahe der
    Stelle (`KnowledgeState.KnownMissingScouts`, Wissens-Schnappschuss Schema 4).
  - Sie halten 15 Tage durch. Bis dahin nimmt eine Expedition, die neben die Stelle kommt, sie
    verletzt mit; danach findet sie sie tot.
  - Mit 25 % (0 Sterne) bis 75 % (5 Sterne) schaffen sie es allein zurück: zur Expedition, die sie
    geschickt hat, solange sie unterwegs ist, sonst in die Basis.
  - Ein Kundschafter mit dem neuen Schwerpunkt „Vermisste“ trägt die genaue Stelle ein.
  - Die Werte stehen in `Scouting/outcome-tables.json` unter `missingScouts`.
  - Texte mit Namen (Markierung „{Name} verschollen“, Meldungen, Berichte, Risikobeschreibung) stehen
    als Vorlagen mit Platzhalter `{names}` in `Scenes/Locales/de.json`, mit einer Form für einen und
    einer für mehrere Kundschafter (`ScoutTextResolver`).
- **Noch offen:**
  - WPF und Unity haben noch keine Oberfläche für das Aussenden aus der Basis, die
    Risikobeschreibung und die Markierung Verschollener; sie kommt mit Schritt 9.

### 3.9 Funde und Auswertung: passt, Fundstücke neu

**Was passt:** Funde im Feld, Auswertung in der Basis über Zeit, Erkenntnisse im Archiv.

**Was neu oder anzupassen ist:**

- **Fundstücke mit Besitzer** (Fraktion oder niemand), Ruf-Wert und Wissenspunkt-Wert.
- Befehle: **zurückgeben** (Ruf), **dem Archiv übergeben** (Wissenspunkte), **vorzeigen** (Herkunft
  erfahren), **Herkunft bestimmen** in der Basis.
- Fundtabellen ziehen heute zufällig (`RollFindingTable`, deterministisch über die Welt). Für Fundorte
  legt künftig der Generator beim Erzeugen der Welt fest, was wo liegt.

**Stand Schritt 6 (Branch `rebuild/fundorte`):** Owner-Entscheidungen vom 7. Dezember 2026.

- Fundorte sind drei neue Varianten des Untersuchungsorts (eingestürzter Unterstand, unscheinbare
  Stelle mit aufgewühlter Erde, Felsnische), kein neuer Archetyp. Der Generator setzt sie mit der
  Gruppe `placement-find-sites` (mindestens einer pro Volk); die Brücke legt auf jeden Fundort ein
  Fundstück und würfelt mit dem Startwert, welches und wem es gehört, jedes Volk mindestens eins.
- Fundstück-Vorlagen liegen in `Findings/find-items.json` (`ownership`: people, nobody, either;
  Fundort-Varianten, Vertrauen bei Rückgabe, Wissenspunkte, Auswertungstage). Sie nennen kein Volk.
  Die erste Insel legt ihre drei Fundstücke von Hand (`authoredPlacements`), eins pro Volk.
- Rollen: Ohne Ingenieurin kann man in den Unterstand kriechen, und dabei wird sicher jemand verletzt
  (die Option sagt es vorher). Aufgewühlte Erde bemerkt nur eine Kundschafterin; ohne sie fehlt die
  Option. Eine Gelehrte erkennt beim Bergen sofort, wem das Stück gehört.
- Vorzeigen im Gespräch sagt, ob es diesem Volk gehört; Zurückgeben bringt Vertrauen (ein Stück hebt
  „fremd“ auf „geduldet“). In der Basis liegt es in der **Fundkammer**: dem Archiv übergeben
  (Basistage, dann Wissenspunkte, Stück weg), Herkunft bestimmen lassen (Basistage, Stück bleibt) oder
  auf die nächste Expedition mitnehmen. Geht die Expedition verloren, ist es verloren.
- Tausch gegen Vorräte kommt später, wenn die Folgenfrage (Abschnitt 22 im Kernkonzept) entschieden ist.
- Die Fundtabellen der übrigen Untersuchungsorte bleiben vorerst unverändert.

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
- Gesperrte Wege sichtbar machen.
- Bekannte Gefahren auf Feldern erkennbar machen und vor dem Betreten die Folgen zeigen.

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
| Zufall im Spiel? | **nie für das Vorankommen der Expedition** (6. Dezember 2026): Eine Expedition scheitert nie durch Pech, nur durch Entscheidungen. Auch Reisen folgen Regeln; Gefahren sind erkennbarer Teil der Welt. Einzige Ausnahme: Trifft ein vorausgeschickter Kundschafter auf eine Gefahr, entscheiden Erfahrung, Verhalten und etwas Glück. Die Welt selbst darf sich mit Zufall aus dem Startwert entwickeln (Wetter, Gebiete, Orte), aber nie ohne Vorwarnung. |
| Kundschafter-Missionen im Vertical Slice? | **behalten** (geändert am 6. Dezember 2026): Wer ausgesandt ist, fehlt in der Gruppe; dafür bringt er Wissen über die Welt mit (Abschnitt 3.8) |
| Träger und Soldaten benannt oder als Einheiten? | **benannt** (7. Dezember 2026): Sie belegen einen Platz; Spezialisten statt Träger heißt weniger Tage unterwegs |
| Reisen per Ziel oder per Feld? | **per Feld** (geändert am 6. Dezember 2026): Die Expedition zieht wie bisher von Feld zu Feld; keine automatische Wegsuche |
| Wie Geheimnisse geschrieben werden | **JSON mit Validator**; ein Werkzeug später |

## 5. Vorgeschlagene Reihenfolge

Jeder Schritt ist für sich testbar und lässt das Spiel lauffähig.

1. **Regeln statt Würfel:** neue Voraussetzungsarten (Wissen, Ruf, Merker, Gegenstand), Ausblenden
   statt Sperren, feste Ergebnisse für Ortsaktionen. Betrifft vor allem
   `LocationInteractionService` und die Ortsdaten.
2. **Rollen bemerken:** neue Bedingungen für Szenenfragmente, Validator-Regel für die Verbindung zur
   Aktion.
3. **Hunger und Gefahren:** Hunger statt Verlust (3a), Gefahren auf Feldern (Wetter, gefährliche
   Wege) als erkennbarer Weltzustand mit festen Folgen (3b). Die Reise bleibt Feld für Feld.
4. **Kundschafter anpassen:** Aussenden aus der Basis, Abwesenheit in der Gruppe, Gefahren auf dem
   Weg mit Erfahrung und etwas Glück, Sterne 0 bis 5, Orte und Gefahren als Wissen.
5. **Ruf-Stufen:** Berechnung, Schwellen in den Fraktionsdaten, Angebote umstellen.
6. **Fundorte und Fundstücke:** Generator, Rückgabe, Archiv.
7. **Geheimnis-Format:** Merker, Spuren und offene Fragen (7a), Format mit Validator und Halven-Kette
   (7b), Moor-Geheimnis (7c), Platzierung als Gruppe (7d).
8. **Hauptziel und Rückschau.**
9. **Oberfläche:** Optionsliste, Panels, Kartenbedienung, Basis-Bildschirm.
10. **Speichern.**

Die Schritte 1 bis 5 betreffen bestehende Kernsysteme und Datenformate; nach `CLAUDE.md` braucht
jeder davon eine Owner-Prüfung, bevor er gemergt wird.
