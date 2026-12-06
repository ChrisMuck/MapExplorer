# Kernkonzept

Status: **Entwurf zur Owner-Prüfung, Stand 6. Dezember 2026.** Die Grundsätze in Abschnitt 3 und der
Aufbau in den Abschnitten 4 bis 6 wurden vom Owner im Text-Prototyp gespielt und bestätigt. Nach
Freigabe ersetzt dieses Dokument die „Locked Current Decisions“ in
`gameconcept/exploration_game_concept.md` als Leitdokument.

Dieses Dokument beschreibt das Spiel in seiner einfachsten Form. Jedes System, jedes Fachkonzept und
jede Umsetzung wird daran gemessen: Dient es der Kernschleife, bleibt es. Sonst kommt es auf „später“
oder entfällt.

Prüfstein: der Text-Prototyp „Die Scheibe von Halven“
(https://claude.ai/artifact/Nz9h3jT82jyqg9X9VsfHY4) und die Beispielkette
`beispielkette_halven.md`.

---

## 1. Die Spielidee

> Eine Expedition folgt Spuren von Ort zu Ort, trifft dort auf Einwohner mit eigenen Regeln und muss
> herausfinden, wie sie sich verhalten sollte, um zu bekommen, was sie sucht, ohne sich alles zu
> verbauen.

Das Spiel ist ein Erkundungs- und Entscheidungsspiel. Es geht nicht um Eroberung, Aufbau oder
Überleben, sondern darum, Orte zu untersuchen, Geheimnisse aufzudecken und die Menschen der Welt zu
verstehen.

## 2. Die Kernschleife

```text
In der Basis: Gruppe wählen, Vorräte packen, Funde auswerten
  -> frei über die Karte reisen
  -> an einem Ort: Situation und Einwohner einschätzen, Vorgehen wählen
  -> Folge: sofort (etwas für die Expedition) und/oder später (die Welt verändert sich)
  -> neue Spuren, neues Wissen, Ruf gewonnen oder verloren
  -> zurück zur Basis, bevor die Vorräte ausgehen
  -> die nächste Expedition kommt weiter, weil die letzte etwas herausgefunden hat
```

Über allem liegt ein Hauptziel, das man nur mit genug Wissen erreicht (Abschnitt 4.1).

## 3. Grundsätze

Diese Grundsätze haben sich im Prototyp bewährt. Sie bestimmen, wie Orte, Einwohner und Folgen
gebaut werden.

### 3.1 Wissen schaltet Möglichkeiten frei

Kluge Optionen erscheinen nur, wenn die Expedition etwas weiß, das sie anderswo erfahren hat. Das
Spiel macht das sichtbar („Weil ihr wisst: …“), damit der Spieler merkt, dass ihm sein Wissen hilft.
Wissen ist der Fortschritt des Spiels, nicht eine Punktzahl.

Beispiel: Am Strand von Halven erfährt man, dass das Küstenvolk Gaben für seine Ertrunkenen ehrt.
Dasselbe Wissen öffnet später die Höhle und hilft beim ersten Kontakt mit den Grauen am Tor.

### 3.2 Regeln statt Würfel

Einwohner reagieren nach festen Regeln. Wer die Regeln kennt, kann ihre Reaktion vorhersagen. Zufall
gibt es nur dort, wo das Spiel nichts erklären muss (Wetter, Reiseereignisse). Ein Scheitern soll
sich anfühlen wie „Hätte ich das Zeichen ernst genommen“, nicht wie Pech.

### 3.3 Rollen bestimmen, was die Expedition bemerkt

Fehlt eine Rolle, **erscheint die Möglichkeit gar nicht**, auch nicht ausgegraut. Die Gelegenheit
kündigt sich im Text durch die Person an, die sie bemerkt:

- Der Sanitäter hört den Husten aus der Hütte. Ohne ihn bemerkt niemand den Fieberkranken.
- Die Gelehrte zeichnet das Zeichen genau ab. Ohne sie bleibt es „verschlungener, als es aussieht“.
- Die Kundschafterin sieht, dass die geschnitzten Gesichter nach Osten schauen.

Die Gruppenwahl in der Basis wird so zur echten Entscheidung. Wer falsch wählt, dem fehlen Antworten.
Was man verpasst hat, zeigt das Spiel spätestens in der Rückschau.

### 3.4 Nichts ist garantiert, aber alles ist begründet

Eine Expedition darf nichts bringen. Wer nur hin und her läuft, findet nichts. Das Spiel schützt
nicht vor leeren Reisen.

Garantiert ist dagegen die **Lesbarkeit**: Jede Regel einer Fraktion zeigt sich durch etwas
Beobachtbares, damit ein Scheitern nachvollziehbar ist. Beispiel: Die Grauen zeigen sich nicht, solange
Bewaffnete dabei sind. Das Spiel zeigt es, indem eine Gestalt kurz erscheint, auf die Waffe eines
Soldaten blickt und verschwindet.

### 3.5 Drei Wege an wichtigen Orten

- **plump:** wirkt, kostet aber etwas (Ruf, Verletzte, Vertrauen);
- **respektvoll:** kostet Zeit oder Vorräte;
- **klug:** braucht Wissen von woanders.

Es gibt keine eindeutig richtige Antwort, aber oft eine kluge dritte, wenn man genug weiß.

### 3.6 Folgen kehren zurück und werden benannt

Verzögerte Folgen machen nur Spaß, wenn der Spieler sie mit ihrer Ursache verbindet. Das Spiel
erinnert deshalb: „Am Pfahl hängt ein schwarz gefärbtes Netz. So war es auch nach Brenn.“ Eine Welt,
die beim Wiederkommen sichtbar anders ist, ist die stärkste Belohnung für mehrere Expeditionen.

Schwere Folgen haben vorher erkennbare Warnzeichen.

## 4. Aufbau eines Durchlaufs

| Ebene | Umfang | Herkunft | Wirkung |
| --- | --- | --- | --- |
| **Hauptziel** | 1 | von Hand | die große Frage; braucht Schlüssel aus den Geheimnissen |
| **Geheimnisse** | 4 bis 6 | von Hand, Auswahl durch den Generator | Ketten aus 4 bis 7 Orten; jedes für sich lösbar, mit eigenen Belohnungen und einem Schlüssel |
| **Begegnungen** | viele, kurz | von Hand | 1 bis 2 Orte: helfen oder nicht, handeln, Gerüchte, Gefahr |
| **Fundorte** | einige | erzeugt | Fundstücke für Fraktionen oder für einen selbst |

### 4.1 Hauptziel

Das Hauptziel kann man nicht zufällig finden. Es ist **durch Wissen verschlossen**: Man kann das Ziel
erreichen und versteht dort trotzdem nichts („Wer nur hingeht, sieht nur ein Tor.“), oder der Weg
dorthin öffnet sich erst mit genug Wissen.

- Der Spieler sammelt **Schlüssel**: Erkenntnisse oder Beziehungen, die das Ziel verständlich machen.
- Man braucht nicht alle, zum Beispiel zwei von drei. Die Route bleibt frei.
- Jeder Schlüssel ist an **mindestens zwei Stellen** zu gewinnen.
- Bei mehreren Geheimnissen soll jeder Schlüssel aus einem **anderen** Geheimnis stammen, damit man
  das Ziel nicht mit einem einzigen Geheimnis löst. (Im Prototyp liefert jedes Geheimnis noch zwei
  Schlüssel.)
- Das Hauptziel hat mehrere Enden, je nachdem, was die Expedition mit ihrem Wissen tut.

### 4.2 Geheimnisse als Netz

Ein Geheimnis hat keinen festen Anfang. Die Expedition kann an jedem seiner Orte einsteigen.

- Jeder Ort funktioniert allein und gibt **mindestens zwei Spuren** zu anderen Orten.
- Jede wichtige Erkenntnis ist an **mindestens zwei, besser drei Stellen** zu finden.
- Optionen hängen am Wissen, nicht an der Reihenfolge der Besuche.

Beispiel: Wer zuerst an die Brücke kommt, hört von einem Wächter, dass Brenn eine Scheibe aus Halven
trug. Die Gelehrte bemerkt, dass das Zeichen an den Pfeilern verwittert ist und irgendwo vollständig
sein muss. Beides führt nach Halven.

### 4.3 Begegnungen

Kurze, von Hand geschriebene Situationen ohne große Kette: eine Händlerin an der Furt, ein verletzter
Jäger im Wald. Sie bringen Vorräte, Ruf, Gerüchte und Stimmung und machen Reisen lebendig. Auch hier
gelten die Rollen: Ohne Sanitäter kann man den Jäger tragen, aber nicht schienen.

### 4.4 Fundorte

Fundorte haben mit den Geheimnissen nichts zu tun und werden **erzeugt**: Der Generator wählt Stellen
auf der Karte, eine Vorlage für den Ort (Wrack, eingestürzter Unterstand, aufgewühlte Erde, Nische in
der Felswand …) und ein Fundstück.

- Manche Fundorte brauchen eine Rolle: Aufgewühlte Erde bemerkt nur eine Kundschafterin. Einen
  eingestürzten Unterstand sichert eine Ingenieurin; ohne sie kann man graben und Verletzte riskieren.
- Fundstücke gehören einer Fraktion oder niemandem. Eine Gelehrte erkennt die Herkunft sofort, sonst
  hilft Vorzeigen oder die Auswertung in der Basis.
- **Zurückgeben bringt Ruf bei der Fraktion, behalten bringt Wissenspunkte** über das Archiv.
  Händler tauschen Fundstücke auch gegen Vorräte.
- Mindestens ein Fundstück pro Fraktion pro Durchlauf, damit Rückgaben als Weg zu jeder Fraktion
  möglich sind.

## 5. Einwohner und Ruf

### 5.1 Einwohner

- Jede Gruppe hat eine **Haltung**, **Regeln und Tabus**, **Bedürfnisse** und manchmal etwas, das sie
  **schützt**.
- Der Spieler erschließt das aus Zeichen, Gerüchten, Verhalten und Funden.
- Einwohner sind Menschen mit Gründen, keine generischen Gegner. Feindseligkeit hat einen Anlass.
- Begegnungen laufen über benannte Personen (Ama, Lio, Seren, Daro, Neva), nicht über eine abstrakte
  Fraktionsanzeige.

### 5.2 Ruf

Jede Fraktion hat einen Ruf in fünf Stufen: **feindlich, fremd, geduldet, willkommen, befreundet.**

| Wirkung | Schwelle (Beispiel aus dem Prototyp) |
| --- | --- |
| Verpflegung tauschen | erst ab „willkommen“ |
| Gespräch überhaupt | manche Fraktionen reden mit Fremden gar nicht (Seren an der Brücke), andere zeigen sich erst ab „geduldet“ (die Grauen) |
| Zugang zu Geschütztem | hoher Ruf als einer von mehreren Wegen (Amas Höhle) |
| Feindlich | Dorf verschlossen, Gespräche verweigert; nur Taten können es wenden |

Ruf entsteht durch Taten (helfen, Tabus achten, Versprechen halten), durch zurückgebrachte Fundstücke
und durch Entscheidungen in den Geheimnissen. Er sinkt durch Gewalt, Diebstahl, gebrochenes Wort und
verratene Geheimnisse.

Ist der Ruf zu niedrig für ein Gespräch, bleiben **Taten** als Weg: eine Wunde versorgen, einen Turm
reparieren, ein Zeichen zeigen.

**Offen:** Im Playtest wirkte Ruf fast nur über Handel. Ruf soll künftig mehr öffnen: Führer, die
Wege abkürzen, Warnungen vor Gefahren, Spuren, die nur Freunde bekommen. Dann wird auch „zurückgeben
oder behalten“ eine schwerere Wahl.

## 6. Der Rahmen: Expedition und Basis

### 6.1 Basis

Jede Expedition beginnt in der Basis:

- **Gruppe wählen:** aus mehr Leuten, als Plätze da sind (anfangs 5). Die Karten zeigen nur grob, was
  eine Rolle kann, nicht, wo sie gebraucht wird.
- **Tragkraft:** 1 Vorrat pro Person, 4 pro Träger. Spezialisten statt Träger heißt weniger Tage
  unterwegs.
- **Vorräte und Medizin auffüllen.** Mehr Medizin, Spezialisten von außerhalb und Ausbauten kosten
  Wissenspunkte.
- **Funde auswerten** kostet Basistage und liefert oft neue Spuren oder Schlüssel.
- **Verletzte pflegen** kostet Zeit. Bis dahin können sie nicht mit.
- Zeit in der Basis verändert die Welt (Abschnitt 6.3).

Wissenspunkte sind knapp: Nach einer Expedition reicht es für einige, nicht für alle Wünsche.

### 6.2 Reise

- Die Expedition bewegt sich frei über eine Karte mit Wegen und **echten Entfernungen in Tagen**.
- **1 Vorrat pro Reisetag.** Gehen die Vorräte aus, hungert die Expedition: Leute werden geschwächt,
  die Stimmung sinkt.
- Verpflegung unterwegs gibt es nur bei Leuten, die einen kennen (Ruf), bei Händlern oder in seltenen
  Verstecken.
- Daraus entsteht Rückkehrdruck: „Noch ein Ort, oder zurück?“
- Eine Expedition, nicht teilbar. Kein Kampfsystem; Konflikte laufen über Entscheidungen, Rollen und
  Regeln.

### 6.3 Mehrere Expeditionen, keine Obergrenze

- Es gibt **keine feste Zahl an Expeditionen**. Die Reise endet, wenn das Hauptziel gelöst ist, wenn
  eine Folge sie beendet oder wenn der Spieler aufhört.
- Druck entsteht durch die Welt: Wer zu lange wartet, verliert etwas. Der Fieberkranke stirbt, der
  Wachturm verfällt, Gelegenheiten verschwinden.
- Was eine Expedition herausgefunden hat, bleibt erhalten. Verlorenes kann später wiedergefunden
  werden.

## 7. Die Welt

- **Mischung aus Handarbeit und Generator.** Geheimnisse, Begegnungen und Hauptziel sind von Hand
  geschrieben und liegen in einer Bibliothek. Jeder Ort einer Kette nennt seine Platzbedingungen
  (Küste, Schlucht, Gebiet einer Fraktion …).
- Der Generator erzeugt Gelände, **wählt für einen Durchlauf eine Auswahl an Geheimnissen**, verteilt
  ihre Orte passend und erzeugt die Fundorte. So entsteht Wiederspielwert, ohne dass Geschichten vom
  Zufall zusammengewürfelt werden.
- Die Welt erinnert sich an frühere Expeditionen.

## 8. Darstellung

- **Das Erlebnis passiert in Szene, Text und Bild.** Szenentexte und Bilder (anfangs Platzhalter)
  tragen Orte und Begegnungen. Mitglieder der Expedition kommentieren, was sie bemerken.
- **Die Karte ist Bühne für Reisen und Orientierung.** Sie zeigt nur Bekanntes. Orte neben bereits
  besuchten erscheinen als unbekannt mit einem groben Hinweis („Steinmännchen im Norden“). Spuren
  tragen Orte mit Namen ein. Gesperrte Wege sind sichtbar, aber nicht begehbar.
- Der vorhandene Low-Poly-Stand reicht für die Karte. Weiterer Ausbau hat keine Priorität.
- Die Darstellung verrät nie mehr, als die Expedition weiß.
- Eine Rückschau am Ende zeigt, wer dabei war, was man herausgefunden hat, was die Welt sich merkt
  und **was man verpasst hat**.

## 9. Was das für den Bestand heißt (Vorschlag)

| Bereich | Einordnung |
| --- | --- |
| Orte mit Zuständen, Aktionen, Spezialisten | **bleibt**, Kern des Spiels; das Schreiben eines Ortes muss deutlich einfacher werden |
| Ergebnistabellen mit Zufall, Risikostufen | **umbauen**: Einwohner reagieren nach Regeln (3.2); Zufall nur noch für Reiseereignisse |
| Spezialisten als Voraussetzung für Aktionen | **umbauen**: fehlende Rolle blendet die Möglichkeit aus und bestimmt, was bemerkt wird (3.3) |
| Fraktionen mit Vertrauen, Zorn, Furcht, Gedächtnis, Vertretern | **bleibt**, ergänzt um den Ruf mit Schwellen (5.2) |
| verzögerte Folgen mit Warnzeichen | **bleibt** |
| Szenentexte, Funde, Beweise, Auswertung in der Basis | **bleibt** |
| Hinweise (Leads) | **ausbauen** zu Geheimnissen als Netz mit mehreren Einstiegen (4.2) |
| Hauptziel mit Schlüsseln | **neu** (4.1) |
| Fundorte mit Fundstücken und Rückgabe | **neu**, erzeugt (4.4) |
| Begegnungen | **neu** als eigene, kurze Inhaltsart (4.3) |
| Vorräte, Medizin, Moral | **bleibt**, als leichter Rahmen |
| Bewegungspunkte, Kapazitätsdetails | **ersetzen** durch Reisetage auf einer Wegekarte und Tragkraft |
| Kundschafter mit Richtung, Dauer, Schwerpunkt, Verhalten | **vereinfachen**: Kundschafter sind eine Rolle in der Gruppe, die bemerkt, schleicht und klettert |
| Basis mit Wissenspunkten und Ausbauten | **vereinfachen**: Gruppe wählen, packen, auswerten, pflegen, wenige Ausbauten |
| feste Zahl an Expeditionen | **entfällt** |
| mehrere Expeditionen, geerbtes Wissen, Bergung | **bleibt** |
| Kartennotizen | **bleibt**, einfach |
| sechs Wissenszustände auf der Karte | **vereinfachen** auf bekannt, unbekannt, gesperrt |
| Expeditionsaufträge mit drei Zieltypen | **entfällt**, ersetzt durch Hauptziel und Geheimnisse |
| automatisches Reisen | **im Kern enthalten**: Reisen über bekannte Wege rechnet das Spiel selbst |
| sechs Expeditionsausgänge, Erhaltungsarten von Wissen | **später** |
| Weltgenerator | **bleibt**, für Gelände, Auswahl und Platzierung der Geheimnisse und Fundorte |
| Low-Poly-Karte V4 bis V6 | **später** |
| Content Workbench | **offen**: erst klären, wie man ein Geheimnis mit mehreren Einstiegen am einfachsten schreibt |
| Speichern in der Basis | **nötig**, technische Grundlage |

## 10. Was der Vertical Slice beweisen muss

Der Text-Prototyp hat gezeigt, dass Wissen, Rollen, Ruf und Folgen ineinandergreifen. Der Vertical
Slice im Spiel muss das auf der echten Karte beweisen:

- zwei Geheimnisse mit mehreren Einstiegen, einige Begegnungen und erzeugte Fundorte;
- ein Hauptziel mit drei Schlüsseln, von denen zwei reichen;
- Gruppenwahl, Tragkraft und Entfernungen so knapp, dass die Wahl wehtut;
- Ruf, der Handel und Gespräche öffnet.

Gelungen ist er, wenn Tester sagen:

- „Ich will wissen, wohin die nächste Spur führt.“
- „Ich hätte jemand anderen mitnehmen sollen.“
- „Ich habe verstanden, warum die Einwohner so reagiert haben, und mache es nächstes Mal anders.“
- „Meine Entscheidung hatte später eine Folge, die Sinn ergibt.“
- „Die nächste Expedition kam weiter, weil ich etwas herausgefunden hatte.“

## 11. Noch offen

- **Setting und zentrales Geheimnis.** Im Prototyp: Drei Völker bewachen gemeinsam etwas, das hinter
  einem Tor schläft und durch Lärm und Eisen geweckt wird. Das ist ein Vorschlag, nicht entschieden.
- Wer gründet die Basis, und wer ist der Spieler in der Welt?
- Welche weiteren Wirkungen Ruf haben soll (5.2).
- Ob es Folgen hat, Fundstücke einer Fraktion an Händler zu verkaufen.
- Balancing: Plätze, Tragkraft, Entfernungen, Wissenspunkte, Preise.
- Wie ein Geheimnis mit mehreren Einstiegen geschrieben und geprüft wird (Format, Werkzeug, Regel
  „jede Erkenntnis an zwei Stellen“ automatisch prüfen).
- Wie lang ein Durchlauf ungefähr sein soll.
