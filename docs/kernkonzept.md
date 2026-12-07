# Kernkonzept

Status: **Einzige Quelle für das Spielkonzept. Stand 6. Dezember 2026.**

Dieses Dokument fasst alle bisherigen Konzepte zusammen. Was hier steht, gilt. Die früheren
Konzepte liegen unter `docs/archiv/` und werden nicht mehr gepflegt; widersprechen sie diesem
Dokument, gilt dieses Dokument. Änderungen am Konzept werden nur hier eingetragen.

Begleitende Dokumente (kein Konzept, sondern Inhalt und Plan):

- `beispielkette_halven.md`: die erste Geheimnis-Kette als ausgeschriebener Inhalt.
- `bestandsanalyse.md`: was vom vorhandenen Code passt, was umgebaut wird, in welcher Reihenfolge.

Prüfstein für alle Grundsätze ist der Text-Prototyp „Die Scheibe von Halven“
(https://claude.ai/artifact/Nz9h3jT82jyqg9X9VsfHY4), den der Owner gespielt hat.

---

# Teil A: Das Spiel

## 1. Spielidee

> Eine Expedition folgt Spuren von Ort zu Ort, trifft dort auf Einwohner mit eigenen Regeln und muss
> herausfinden, wie sie sich verhalten sollte, um zu bekommen, was sie sucht, ohne sich alles zu
> verbauen.

Das Spiel ist ein **Erkundungs- und Entscheidungsspiel**. Es geht darum, Orte zu untersuchen,
Geheimnisse aufzudecken und die Menschen der Welt zu verstehen.

Es ist ausdrücklich **nicht**: ein 4X-Spiel, ein Aufbauspiel, ein Survival- oder Crafting-Spiel, ein
Eroberungsspiel oder ein taktisches Kampfspiel. Gewalt kann vorkommen, ist aber eine Folge unter
vielen, nie das Hauptspiel.

Das Grundgefühl:

> Wir gehen ins Unbekannte, wir verlieren Leute, wir hinterlassen Spuren, wir lernen, und die nächste
> Expedition kommt weiter.

## 2. Kernschleife

```text
In der Basis: Gruppe wählen, Kundschafter aussenden, Vorräte packen, Funde auswerten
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
Spiel macht das sichtbar („Weil ihr wisst: …“). Wissen ist der Fortschritt des Spiels, nicht eine
Punktzahl.

Beispiel: Am Strand von Halven erfährt man, dass das Küstenvolk Gaben für seine Ertrunkenen ehrt.
Dasselbe Wissen öffnet später die Höhle und hilft beim ersten Kontakt mit den Grauen am Tor.

### 3.2 Kein Scheitern durch Pech

> Eine Expedition scheitert nie durch Pech, nur durch Entscheidungen.

- Einwohner und Orte reagieren nach **festen Regeln**. Wer die Regeln kennt, kann die Reaktion
  vorhersagen. Ortsaktionen haben feste Ergebnisse; verschiedene Ausgänge entstehen durch verschiedene
  Vorgehen mit verschiedenen Voraussetzungen.
- **Es gibt keinen Zufall, der während des Spiels über Erfolg oder Scheitern der Expedition
  entscheidet**, auch nicht auf Reisen. Einzige Ausnahme sind vorausgeschickte Kundschafter (siehe
  unten und Abschnitt 6.3).
- **Gefahren sind Teil der Welt** und vorher erkennbar: Wetter zieht auf, ein Weg ist gefährlich, ein
  Gebiet wird bewacht. Kundschafter, Einwohner, Zeichen und das Gelände selbst warnen davor.
- Wer trotz Warnung geht, trägt **sichere Folgen**: Wer in das angekündigte Unwetter zieht, sitzt fünf
  Tage fest. Wer den als gefährlich bekannten Weg nimmt, verliert Vorräte. Rollen können Folgen
  mildern (Träger sichern Lasten, ein Ingenieur sichert einen Steig).
- Wer ins **Unbekannte** geht, weiß, dass es unbekannt ist. Auch dort haben schwere Folgen Vorzeichen,
  die man rechtzeitig sehen kann, etwa eine Wolkenwand am Vortag.
- **Zufall bestimmt nie das Vorankommen der Expedition**: nicht, was eine Handlung bewirkt, nicht, was
  auf einem Weg passiert.
- **Ausnahme Kundschafter** (Entscheidung vom 6. Dezember 2026): Wer einen Kundschafter vorausschickt,
  geht bewusst ein Risiko ein. Zufall wirkt nur, wenn der Kundschafter auf seinem Weg auf eine Gefahr
  trifft (Unwetter, gefährlicher Weg, bewachtes Gebiet). Ohne Gefahr kommt er pünktlich und heil
  zurück. Wie es ausgeht, hängt von seiner **Erfahrung**, seinem **Verhalten** und der Art der Gefahr
  ab. Der Zufall kommt aus dem Startwert der Welt, ist reproduzierbar und lässt sich nicht neu
  auswürfeln. Vor dem Aussenden ist das Risiko in Worten erkennbar, danach erzählt der Bericht, was
  geschah.
- **Die Welt entwickelt sich dagegen auch mit Zufall** (Entscheidung vom 6. Dezember 2026): Unwetter
  entstehen und ziehen weiter, Völker übernehmen oder verlassen Gebiete, Orte verändern sich mit der
  Zeit. Dieser Zufall kommt aus dem Startwert der Welt und ist reproduzierbar. Er trifft die Expedition
  **nie ohne Vorwarnung**: Was sie betrifft, kündigt sich an, bevor es wirkt (eine Wolkenwand am
  Vortag, Pfähle an einer neuen Grenze, Gerüchte über ein verlassenes Dorf).
- Wer zu lange wartet, findet einen Ort womöglich unter **anderen Bedingungen** vor: Ein Fund ist
  schwerer zu erreichen, ein Rätsel verlangt anderes Wissen, ein Volk ist weitergezogen. Auch das ist
  eine Folge von Entscheidungen, nicht Pech.

Ein Scheitern soll sich anfühlen wie „Hätte ich auf Mara gehört“, nie wie Pech.

### 3.3 Rollen bestimmen, was die Expedition bemerkt

Fehlt eine Rolle, **erscheint die Möglichkeit gar nicht**, auch nicht ausgegraut. Die Gelegenheit
kündigt sich im Text durch die Person an, die sie bemerkt:

- Der Sanitäter hört den Husten aus der Hütte. Ohne ihn bemerkt niemand den Fieberkranken.
- Die Gelehrte zeichnet das Zeichen genau ab. Ohne sie bleibt es „verschlungener, als es aussieht“.
- Die Kundschafterin sieht, dass die geschnitzten Gesichter nach Osten schauen.

Die Gruppenwahl wird so zur echten Entscheidung. Wer falsch wählt, dem fehlen Antworten. Was man
verpasst hat, zeigt das Spiel spätestens in der Rückschau.

### 3.4 Nichts ist garantiert, aber alles ist begründet

Eine Expedition darf nichts bringen. Wer nur hin und her läuft, findet nichts. Das Spiel schützt
nicht vor leeren Reisen.

Garantiert ist dagegen die **Lesbarkeit**: Jede Regel einer Fraktion zeigt sich durch etwas
Beobachtbares, damit ein Scheitern nachvollziehbar ist. Beispiel: Die Grauen zeigen sich nicht, solange
Bewaffnete dabei sind. Das Spiel zeigt es, indem eine Gestalt kurz erscheint, auf die Waffe eines
Soldaten blickt und verschwindet.

Schwere, nicht umkehrbare Folgen haben vorher erkennbare Warnzeichen.

### 3.5 Drei Wege an wichtigen Orten

- **plump:** wirkt, kostet aber etwas (Ruf, Verletzte, Vertrauen);
- **respektvoll:** kostet Zeit oder Vorräte;
- **klug:** braucht Wissen von woanders.

Es gibt keine eindeutig richtige Antwort, aber oft eine kluge dritte, wenn man genug weiß.

Daraus entsteht die Schwierigkeit: Fehlt das Wissen oder die passende Rolle, bleiben an manchen Orten
nur die plumpen, aggressiveren Wege übrig, und die kosten etwas. Wer gut vorbereitet kommt, hat die
Wahl.

### 3.6 Folgen kehren zurück und werden benannt

Verzögerte Folgen machen nur Spaß, wenn der Spieler sie mit ihrer Ursache verbindet. Das Spiel
erinnert deshalb: „Am Pfahl hängt ein schwarz gefärbtes Netz. So war es auch nach Brenn.“ Eine Welt,
die beim Wiederkommen sichtbar anders ist, ist die stärkste Belohnung für mehrere Expeditionen.

### 3.7 Gestaltungsregeln

1. Erkundung ist der Kern.
2. Wissen ist Fortschritt.
3. Die Karte erklärt sich nicht selbst.
4. Hexfelder sind die Datenstruktur, nicht die Optik.
5. Kampf ist eine Folge, nicht das Spiel.
6. Die Basis unterstützt die Erkundung, sie beherrscht sie nicht.
7. Fraktionen reagieren auf Verhalten, Zusammensetzung der Gruppe und frühere Expeditionen.
8. Diplomatie ist eine Form der Erkundung.
9. Scheitern erzeugt Geschichte.
10. Altes Wissen ist nützlich, aber nicht immer sicher.
11. Orte stellen Fragen, nicht nur Belohnungen.
12. Der Spieler deutet Hinweise, statt Questmarkern zu folgen.
13. Bilder und Texte verraten nie mehr, als die Expedition weiß.
14. Das Spiel bleibt fokussiert und driftet nicht ins 4X, in Kampf, Survival oder Aufbau ab.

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
- Bei mehreren Geheimnissen stammt jeder Schlüssel aus einem **anderen** Geheimnis, damit man das Ziel
  nicht mit einem einzigen Geheimnis löst. (Im Prototyp liefert jedes Geheimnis noch zwei Schlüssel.)
- Das Hauptziel hat mehrere Enden, je nachdem, was die Expedition mit ihrem Wissen tut.

### 4.2 Geheimnisse als Netz

Ein Geheimnis hat keinen festen Anfang. Die Expedition kann an jedem seiner Orte einsteigen.

- Jeder Ort funktioniert allein und gibt **mindestens zwei Spuren** zu anderen Orten.
- Jede wichtige Erkenntnis ist an **mindestens zwei, besser drei Stellen** zu finden.
- Optionen hängen am Wissen, nicht an der Reihenfolge der Besuche.
- Spuren sind vage: eine Richtung, ein Merkmal, ein Name. Nie eine Koordinate, nie ein Questmarker.
  Spuren können falsch oder veraltet sein, je nachdem, wer sie gibt.

Beispiel: Wer zuerst an die Brücke kommt, hört von einem Wächter, dass Brenn eine Scheibe aus Halven
trug. Die Gelehrte bemerkt, dass das Zeichen an den Pfeilern verwittert ist und irgendwo vollständig
sein muss. Beides führt nach Halven.

Ein Geheimnis besteht aus drei Bausteinen:

- **Merker** halten fest, was durch Entscheidungen geschehen ist (der Wächter wurde gewarnt, das Grab
  blieb unberührt). Sie gehören zur Welt. Optionen und Szenentexte können verlangen, dass ein Merker
  gesetzt oder nicht gesetzt ist; passt es nicht, fehlt die Option.
- **Spuren** stehen als Text im Archiv und als vager Bereich auf der Karte. Der Ort liegt darin, aber
  nicht unbedingt in der Mitte. Erreicht die Expedition ihn, ist die Spur verfolgt und der Ort bekannt.
- **Offene Fragen** entstehen unterwegs und gelten als beantwortet, sobald die Expedition das passende
  Wissen hat. Sie ersetzen ein Questlog.

Ein Geheimnis ist ein eigenes Datendokument. Es enthält auch die Optionen seiner Orte und nennt
Rollen wie „Hüter der Höhle“ oder „Brückenwache“. In erzeugten Welten besetzt der Generator diese
Rollen mit ausgewürfelten Völkern, die Texte nutzen Platzhalter; auf der ersten Insel sind sie fest.

An einem Ort eines Geheimnisses gelten nur dessen Optionen; die allgemeinen Aktionen seiner Ortsart
fallen weg. Jede Option hat genau eine Folge, die aus Wissen, Rollen, Merkern und Ruf folgt. Gespräche
mit Bewohnern stehen in den Folgetexten der Optionen; Ruf, Handel und Fundstücke bleiben beim
Gespräch mit dem Volk. Hat ein Ort eigenen Text, beschreibt nur dieser Text den Ort, sobald einer
seiner Bausteine passt.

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
- **Zurückgeben bringt Ruf bei der Fraktion, behalten bringt Wissenspunkte** über das Archiv. Händler
  tauschen Fundstücke auch gegen Vorräte.
- Mindestens ein Fundstück pro Fraktion pro Durchlauf, damit Rückgaben als Weg zu jeder Fraktion
  möglich sind.
- **Entschieden am 7. Dezember 2026:** Wem ein Fundstück gehört, würfelt der Generator mit dem
  Startwert aus; die Vorlagen nennen kein Volk. Fehlt die Rolle zum Sichern, ist die Folge sicher und
  vorher genannt (wer ohne Stützen in den Unterstand kriecht, verletzt sich); fehlt die Rolle zum
  Bemerken, fehlt die Möglichkeit ganz. **Vorzeigen** sagt, ob es dem Volk gehört.
- Zurückgebrachte Fundstücke liegen in der **Fundkammer** der Basis. Von dort gehen sie ans Archiv
  (Auswertung über Basistage, dann Wissenspunkte; das Stück ist weg), werden nur auf ihre Herkunft
  untersucht (Basistage, das Stück bleibt) oder kommen auf die nächste Expedition mit, um sie
  zurückzugeben. Was eine verlorene Expedition trug, ist verloren.

## 5. Einwohner und Ruf

### 5.1 Einwohner

- Jede Gruppe hat eine **Haltung**, **Regeln und Tabus**, **Bedürfnisse**, **Werte** und manchmal
  etwas, das sie **schützt**.
- Der Spieler erschließt das aus Zeichen, Gerüchten, Verhalten und Funden. **Gebietsgrenzen sind
  unsichtbar** und werden aus Zeichen erschlossen (Pfähle, Markierungen, Wächter, Verhalten).
- Einwohner sind Menschen mit Gründen, keine generischen Gegner. Feindseligkeit hat einen Anlass.
- Begegnungen laufen über **benannte Personen** (Wächter, Bote, Händlerin, Älteste), nicht über eine
  abstrakte Fraktionsanzeige. Der Zugang zu Anführern ist gestaffelt.
- Fraktionen **erinnern sich** über Expeditionen hinweg an große Taten.
- Die **Zusammensetzung der Gruppe** wirkt: Soldaten beeindrucken manche und verschrecken andere.
- Betritt die Expedition ein Gebiet, reagiert die Fraktion nach ihren Regeln: beobachten, warnen, einen
  Boten schicken, angreifen.

### 5.2 Die drei Völker der ersten Insel

| Volk | Haltung | Was es schützt | Was es lehrt |
| --- | --- | --- | --- |
| **Küstenvolk** (Halven) | offen, vorsichtig nach schlechter Erfahrung | die Höhle der Ertrunkenen, die Erinnerung | Hilfe und Respekt öffnen Türen; Einwohner wissen mehr als die Expedition |
| **Grenzwächter** | regelstreng, wortkarg, nicht grausam | die Brücke über die Schlucht | verborgene Grenzen, Warnzeichen, Wort halten; Angriff ist nicht die Lösung |
| **Die Grauen** (die Verborgenen) | still, scheu, gefährlich für Lärmende | die Tür im Osten | dass die Gefährlichen nicht die Bösen sein müssen; wer schützt eigentlich was? |

Diese drei Völker sind der **erste Satz** für das MVP und die von Hand geschriebene erste Insel, kein
fester Bestand. Weitere Völker, Haltungen, Fundstücke und Fundorte kommen als Daten dazu. In
generierten Welten ist **nicht festgelegt, wer offen, vorsichtig oder abwehrend ist**: der Generator
würfelt die Haltung jedes Volks mit dem Startwert aus und wählt dazu eines der Haltungsprofile
(Abschnitt 10). Ein neuer Durchlauf verrät also nicht, wie ein Volk zur Expedition steht; die Grauen
oder die Grenzwächter sind nicht von vornherein die „Feinde“.

### 5.3 Ruf

Jede Fraktion hat einen Ruf in fünf Stufen: **feindlich, fremd, geduldet, willkommen, befreundet.**

| Wirkung | Schwelle (Beispiel aus dem Prototyp) |
| --- | --- |
| Verpflegung tauschen | erst ab „willkommen“ |
| Gespräch überhaupt | manche reden mit Fremden gar nicht (Seren an der Brücke), andere zeigen sich erst ab „geduldet“ (die Grauen) |
| Zugang zu Geschütztem | hoher Ruf als einer von mehreren Wegen (Amas Höhle) |
| Feindlich | Dorf verschlossen, Gespräche verweigert; nur Taten können es wenden |

- Ruf entsteht durch Taten (helfen, Tabus achten, Versprechen halten), durch zurückgebrachte
  Fundstücke und durch Entscheidungen in Geheimnissen. Er sinkt durch Gewalt, Diebstahl, gebrochenes
  Wort und verratene Geheimnisse.
- Ist der Ruf zu niedrig für ein Gespräch, bleiben **Taten** als Weg: eine Wunde versorgen, einen Turm
  reparieren, ein Zeichen zeigen.
- Ruf ist **kein eigener Wert**. Taten ändern Vertrauen, Zorn und Furcht einer Fraktion; die
  Ruf-Stufe wird daraus berechnet. Furcht wirkt auf Reaktionen, nicht auf die Stufe. Die genauen
  Werte bleiben für den Spieler verborgen; er sieht die Stufe und das Verhalten der Leute.
- **Berechnung** (Owner-Entscheidung vom 7. Dezember 2026): Vertrauen minus Zorn, mit festen Grenzen
  in den Daten: bis −20 feindlich, bis 9 fremd, bis 29 geduldet, bis 59 willkommen, ab 60 befreundet.
- **Dauerhaft feindlich:** Ein gebrochenes Versprechen oder ein Angriff kann ein Volk für immer
  feindlich machen (Wirkung in den Daten). Dann bleibt die Stufe „feindlich“, egal wie viel Vertrauen
  danach entsteht.
- **Gespräch:** Jedes Volk legt in seinen Daten fest, ab welcher Stufe es redet. Darunter bleibt die
  Begegnung verschlossen, und der Spieler erfährt den Grund. Mit „feindlich“ redet niemand.
- **Angebote** verlangen eine Ruf-Stufe. Verpflegung gibt es ab „willkommen“ gegen Wissenspunkte und
  ab „befreundet“ ohne Kosten; Tauschwaren kommen mit den Fundstücken dazu. Angebote über der
  aktuellen Stufe werden gesperrt mit Grund gezeigt.
- **Ausbauen:** Ruf soll mehr öffnen als Handel: Führer, die Wege abkürzen, Warnungen vor Gefahren,
  Spuren, die nur Freunde bekommen. Dann wird auch „zurückgeben oder behalten“ eine schwerere Wahl.

## 6. Die Expedition

### 6.1 Mitglieder

- Eine kleine Gruppe **benannter Mitglieder** mit festen Rollen, kein Heer. Verluste sollen
  emotional zählen.
- Jedes Mitglied hat eine **dauerhafte Lebensgeschichte**: Expeditionen, Verletzungen, Funde,
  Begegnungen. Sie darf beliebig lang werden; die Oberfläche hält sie lesbar.
- Mitglieder sammeln **Erfahrung** (Sterne 0 bis 5, Entscheidung vom 6. Dezember 2026): durch die
  Rückkehr von einer Expedition und dadurch, dass sie Gefahren überstehen. Wer genug erlebt hat,
  bekommt einen Stern. Erfahrene Leute sind schwer zu ersetzen; ein erfahrener Kundschafter weiß in
  Unwetter und gefährlichem Gebiet, was zu tun ist, und kommt meist heil durch.
- Mitglieder kommentieren unterwegs, was sie bemerken. Das ist Hinweis, Charakter und Hilfesystem
  zugleich.
- Es gibt genau **eine Expedition**. Sie lässt sich nicht teilen; nur Kundschafter verlassen sie
  zeitweise (Abschnitt 6.3).

### 6.2 Rollen

| Rolle | Bemerkt und kann |
| --- | --- |
| **Kundschafter** | sieht Spuren, Markierungen, Wasserstände; schleicht, klettert; kann vorausgeschickt werden |
| **Soldat / Wache** | hält Wache, deckt Rückzüge, schützt bei Gefahr; schreckt manche ab, verschreckt andere |
| **Träger** | trägt mehr Vorräte (4 statt 1) |
| **Sanitäter** | erkennt Krankheiten und Wunden, versorgt Verletzte, erkennt fremde Heilkunde |
| **Gelehrte / Vermittlerin** | liest Zeichen und Schriften, zeichnet genau ab, erkennt Herkunft, deutet Bilder |
| **Ingenieur** | versteht Stein, Holz und Seil: repariert, sichert, setzt Haken, baut |

### 6.3 Kundschafter aussenden

Kundschafter können **von der Basis oder von der Expedition aus** vorausgeschickt werden.

- Der Spieler gibt eine **Richtung** (acht grobe Himmelsrichtungen), eine **Dauer** (1 bis 5 Tage),
  einen **Schwerpunkt** (Gelände, Gefahren, Spuren von Völkern, Orte, sichere Wege, Wasser, Vermisste,
  Grenzen) und ein **Verhalten** (vorsichtig, normal, riskant). Kein Zielfeld.
- **Das Abwägen:** Wer unterwegs ist, **fehlt in der Gruppe**. Schickt man Mara voraus, kann sie in
  Halven nicht auf die Speere am Pfahl hinweisen und an der Schlucht nicht klettern. Dafür kommt sie
  mit Wissen zurück, das die Gruppe sonst nicht hätte.
- Kundschafter bringen: Orte in der Richtung (als Hinweis oder mit Namen), Spuren, Grenzen, gesehene
  Unwetter und gefährliche Wege. **Berichte enthalten Hinweise, keine Lösungen.** Was im Bericht
  steht, ist wahr; wie genau er ist, hängt von Erfahrung, Verhalten und Dauer ab.
- Auch Kundschafter treffen auf die **Regeln der Völker**: Grenzwächter stellen sie, die Grauen meiden
  sie oder führen sie im Kreis. Ob ein Kundschafter auf eine Gefahr trifft, folgt aus der Welt in
  seiner Richtung. **Wie er sie übersteht, ist Erfahrung und etwas Glück** (Abschnitt 3.2):
  - Vorsichtig wartet er ab oder geht außen herum: oft später, nie verletzt.
  - Normal kommt er meist durch; unerfahren auch mal später oder verletzt.
  - Riskant geht er hindurch und sieht mehr; unerfahren wird er oft verletzt, in schweren Gefahren
    kann er verschollen gehen. Erfahren kommt er meist heil durch.
  - Ohne Gefahr auf dem Weg kommt jeder pünktlich und heil zurück.
- Ausgänge: pünktlich zurück, verspätet, verletzt, verschollen. Wer nicht zurückkommt, erzeugt
  Ungewissheit („Mara hätte heute zurück sein sollen.“).
- **Verschollene** (Owner-Entscheidung vom 7. Dezember 2026) bleiben verletzt an der Stelle der Gefahr
  zurück. Sie gelten als vermisst, bis man sie findet oder sie zurückkehren:
  - Die Karte zeigt eine eigene Markierung „{Name} verschollen“ in der **ungefähren Gegend**, nicht auf
    dem genauen Feld. Namen sind in allen Texten Platzhalter, denn es gibt viele Kundschafter. Gefunden wird ein Verschollener, wenn eine Expedition (auch eine spätere) bis an
    sein Feld herankommt. Ein Kundschafter mit Schwerpunkt „Vermisste“ kann die Stelle genau ausmachen.
  - **Verletzt hält er sich nur begrenzt** (Zeit, die in den Daten steht); der Bericht sagt das
    vorher in Worten. Wer ihn rechtzeitig findet, nimmt ihn verletzt mit; danach findet man ihn tot.
  - Ein Verschollener kann es **verletzt auch allein zurückschaffen**, zu dem, der ihn geschickt hat,
    oder in die Basis. Ob und wann, entscheidet der Zufall aus dem Startwert, gewichtet nach Erfahrung
    (Ausnahme aus Abschnitt 3.2). Bis dahin gilt er als vermisst.
  - Wer in einem **fremden Gebiet** verschwindet, ist bei diesem Volk **festgehalten** und stirbt
    nicht. Ab Ruf „geduldet“ kann die Expedition ihn im Gespräch zurückfordern; darunter braucht es
    zuerst Taten, die den Ruf heben.
- Kundschafter kehren zu dem zurück, der sie geschickt hat. Wer aus der Basis schickt, kann warten
  (Zeit vergeht, die Welt verändert sich) oder ohne den Kundschafter aufbrechen.
- Völker können Kundschafter entdecken. Das wirkt auf den Ruf.

### 6.4 Konflikte

Es gibt **kein Kampfsystem und keinen Kampfbildschirm**. Konflikte werden über Entscheidungen, Rollen
und Regeln aufgelöst: zurückweichen, verhandeln, Waffen niederlegen, Stärke zeigen, Vorräte abgeben,
fliehen. Soldaten machen Rückzüge sicherer und senken Verletzungen; sie lösen nicht jedes Problem.

## 7. Basis und Fortschritt

### 7.1 Die Basis

Jede Expedition beginnt in der Basis. Die Basis ist **Vorbereitungs- und Erinnerungsort**, kein
Aufbauspiel und keine Wirtschaft.

- **Gruppe wählen:** aus mehr Leuten, als Plätze da sind (anfangs 5). Die Karten zeigen nur grob, was
  eine Rolle kann, nicht, wo sie gebraucht wird.
- **Kundschafter aussenden** (Abschnitt 6.3).
- **Tragkraft:** 1 Vorrat pro Person, 4 pro Träger. Spezialisten statt Träger heißt weniger Tage
  unterwegs. Träger und Wachen sind benannte Leute und belegen einen Platz wie alle anderen; es gibt
  keine unbenannten Einheiten. (Entscheidung vom 7. Dezember 2026.)
- **Vorräte und Medizin auffüllen:** Die Gruppe packt so viele Vorräte, wie sie tragen kann, oder
  weniger. Jede Expedition nimmt 3 Medizin mit; Medizin zählt nicht zur Tragkraft, mehr davon kostet
  Wissenspunkte.
- **Fundkammer:** zurückgebrachte Fundstücke warten hier auf Archiv, Herkunftsbestimmung oder die
  nächste Expedition (Abschnitt 4.4).
- **Funde auswerten:** kostet Basistage, nie Wissenspunkte. Die Auswertungsliste beginnt leer und füllt
  sich nur mit echten Funden. Ergebnisse liefern oft neue Spuren oder Schlüssel.
- **Verletzte pflegen** kostet Zeit; bis dahin können sie nicht mit.
- **Wenige Ausbauten**, etwa ein weiterer Platz in der Gruppe.
- **Spezialisten von außerhalb** holen (für Wissenspunkte oder gegen Wartezeit).
- Ein **Archiv** sammelt Berichte, Erkenntnisse, Funde und Notizen, durchsuchbar.

### 7.2 Wissenspunkte

- Wissenspunkte entstehen, wenn eine Expedition zurückkehrt: für neues Wissen und für Fundstücke, die
  dem Archiv übergeben werden.
- Sie sind die **einzige Währung** der Basis: Spezialisten, Ausrüstung, Medizin, Ausbauten.
- Sie sind **knapp**: Nach einer Expedition reicht es für einige, nicht für alle Wünsche.
- Ausgeben löscht kein Wissen. Bei null Punkten ist der Spieler nie blockiert; eine einfache Expedition
  geht immer.

### 7.3 Mehrere Expeditionen

- Es gibt **keine feste Zahl an Expeditionen**. Die Reise endet, wenn das Hauptziel gelöst ist, wenn
  eine Folge sie beendet oder wenn der Spieler aufhört.
- Druck entsteht durch die Welt: Wer zu lange wartet, verliert etwas. Der Fieberkranke stirbt, der
  Wachturm verfällt, Gelegenheiten verschwinden. Zeit vergeht auch in der Basis.
- Was eine Expedition herausgefunden hat, bleibt erhalten. Verlorenes kann später wiedergefunden
  werden.

## 8. Reise und Rückkehrdruck

- Die Expedition zieht **Feld für Feld** mit **6 Bewegungspunkten pro Tag** (Balancing vom 7. Dezember
  2026). Grasland und Küste kosten 1, Wald und Hügel 2, Gebirge und Sumpf 3; sind die Punkte
  aufgebraucht, endet der Tag. Den Weg wählt der Spieler selbst, es gibt keine automatische Wegsuche.
  (Entscheidung vom 6. Dezember 2026.)
- **Wetter und gefährliche Wege** sind Teil der Welt. Bekannte Gefahren sind auf der Karte erkennbar,
  und wer ein Feld mit bekannter Gefahr betreten will, sieht vorher die Folgen („Unwetter im Norden
  angekündigt: bis zu fünf Tage festsitzen“). Wer trotzdem geht, trägt die Folgen sicher; Rollen können
  sie mildern (Abschnitt 3.2).
- **1 Vorrat pro Reisetag.** Gehen die Vorräte aus, **hungert** die Expedition: Leute werden
  geschwächt, die Stimmung sinkt. Sie ist dadurch nicht sofort verloren.
- Verpflegung unterwegs gibt es nur bei Leuten, die einen kennen (Ruf), bei Händlern oder in seltenen
  Verstecken.
- **Rückkehrdruck** entsteht aus nachvollziehbaren Grenzen, nicht aus Timern: Vorräte, Verletzte,
  Stimmung, fehlende Rollen. Die Frage lautet immer wieder: „Noch ein Ort, oder zurück?“
- Ressourcen der Expedition: **Vorräte, Medizin, Stimmung** und die **Tragkraft** der Gruppe.
- Rasten kostet einen Tag; ein Sanitäter kann dabei Verletzte mit Medizin versorgen.

## 9. Wissen

- **Weltwahrheit, Wissen und Spielernotizen bleiben getrennt.** Die Welt kennt die Wahrheit, die
  Expedition kennt nur, was sie erfahren hat, und der Spieler notiert, was er vermutet.
- **Wissen** sind benannte Erkenntnisse mit stabiler Kennung („Die Grenzwächter schauen nach Osten“).
  Sie wirken sofort als Voraussetzung für Optionen.
- **Offene Fragen** ersetzen ein Questlog. Sie entstehen durch Spuren und Begegnungen und werden durch
  Wissen beantwortet. Keine „0/3“-Ziele.
- **Spuren** machen Orte bekannt; sie entstehen durch Gespräche, Funde, Auswertung und Kundschafter.
- **Kartenwissen:** Felder sind unbekannt, gemeldet, bestätigt oder alt/zweifelhaft. Orte sind
  bekannt, nur als Hinweis bekannt oder unbekannt.
- **Gesichert und ungesichert:** Wissen wirkt sofort in der Expedition. Wissenspunkte entstehen erst bei
  der Rückkehr; Fundstücke zählen nur, wenn sie die Basis erreichen. Was ein vermisster Kundschafter
  wusste, ist zunächst verloren.
- **Spielernotizen:** Markierungen und Freitext auf der Karte, schnell anzulegen.

## 10. Welt und Generator

- Die erste Welt ist eine **Insel** mit drei Völkern (Abschnitt 5.2), Küste, Flüssen, Wäldern,
  Hügeln, Moor und einer großen Schlucht.
- Die Welt ist **dauerhaft, aber nicht statisch**: Wege, Brücken, geöffnete und geplünderte Orte
  bleiben; Patrouillen, Gefahren und Haltungen ändern sich.
- **Mischung aus Handarbeit und Generator:** Geheimnisse, Begegnungen und Hauptziel sind von Hand
  geschrieben und liegen in einer Bibliothek. Der Generator erzeugt Gelände, Siedlungen und
  Fraktionsgebiete, **wählt für einen Durchlauf eine Auswahl an Geheimnissen**, verteilt ihre Orte nach
  deren Platzbedingungen („Höhle nahe dem Fischerdorf an der Küste“, „Lager flussaufwärts“) und erzeugt
  die Fundorte.
- Der Generator ist **deterministisch**: gleicher Startwert, gleiche Welt.
- **Rollen werden ausgewürfelt, nicht festgeschrieben:** Welches Volk welche Haltung hat, welches
  Haltungsprofil, welches Zeichen und welches Gebiet es bekommt, entscheidet der Startwert. Ein
  Haltungsprofil nennt seine Haltung (`disposition`); gibt es mehrere Profile für dieselbe Haltung, wählt
  der Startwert eines davon. Inhalte, die für generierte Welten gedacht sind, nennen deshalb kein
  bestimmtes Volk, sondern nutzen Platzhalter (`{faction}`) oder allgemeine Worte. Nur die von Hand
  geschriebene erste Insel hat feste Völker mit festen Rollen: Sie ist der MVP und wird später das
  **geführte Tutorial**; danach folgen generierte Welten.
- Orte bestehen aus **Archetyp, Variante, Modifiern, Inhaltsprofil und Zustand**. Neue Inhalte
  entstehen vorrangig innerhalb der vorhandenen Archetypen; ein neuer Archetyp ist eine eigene
  Entscheidung.

## 11. Setting und Ton

- Ernst, rätselhaft, menschlich. Übernatürliches bleibt zurückhaltend und mehrdeutig.
- Die Expedition ist Gast, nicht Eroberer.
- Im Prototyp: Drei Völker bewachen gemeinsam etwas, das hinter einem Tor schläft und durch Lärm und
  Eisen geweckt wird. Das ist ein Vorschlag für das zentrale Geheimnis, nicht entschieden
  (Abschnitt 22).

---

# Teil B: Darstellung

## 12. Karte

- Die Welt liegt auf einem **verborgenen logischen Hexraster**. Hexlinien sind in der normalen
  Darstellung nicht zu sehen, höchstens als Hilfe für Entwickler.
- Darstellung in **Low-Poly-3D** mit fester Neigung und **frei drehbarer orthografischer Kamera**.
  Relief (Schluchten, Hügel, Berge) ist **nur Optik**; logisch bleiben die Felder eben.
- Die Kamera bewegt sich **nie von selbst**; die Drehung wird nicht gespeichert.
- Orte, Figuren und Tiere werden aus einem **offenen Baukasten** zusammengesetzt; ihr Aussehen ergibt
  sich aus Daten (Archetyp, Variante, Zustand, Modifier, Wissensgrad).
- Hindernisse (Schlucht, Fluss, Mauer) sind Linien- oder Flächenobjekte mit Zustand. Was die Logik
  sperrt, sieht man gesperrt. Straßen und Flüsse sind durchgehend verfolgbar.
- **Fraktionsgebiete werden nicht farbig gezeigt**; Völker erkennt man an ihren Zeichen.
- Die Karte zeigt **nur Bekanntes**. Orte neben besuchten erscheinen als unbekannt mit einem groben
  Hinweis („Steinmännchen im Norden“). Spuren tragen Orte mit Namen ein. Gesperrte Wege sind sichtbar,
  aber nicht begehbar.
- Tageszeit und Licht sind Stimmung ohne Spielwirkung. Wetter ist nur dann mehr als Stimmung, wenn es
  als Gefahr Teil der Welt ist (Abschnitt 3.2); dann ist es auch auf der Karte erkennbar.
- Die Karte ist **Bühne für Reisen und Orientierung**; das Erlebnis selbst passiert in Szene, Text und
  Bild. Weiterer Ausbau der Kartendarstellung (Figurengruppen, Tiere) hat keine Priorität.

## 13. Oberfläche

- **Die Karte ist die Hauptbühne.** Statusleiste oben (Tag, Vorräte, Medizin, Stimmung, Meldungen),
  Kontext links (gewählter Ort, Zeichen, Notizen), Expedition rechts (Gruppe, Kundschafter, Berichte,
  Wissen, Archiv), Aktionen unten.
- **Optionen an Orten:** Nur Möglichkeiten, deren Rollen- und Wissensvoraussetzungen erfüllt sind,
  werden gezeigt. Eine durch Wissen freigeschaltete Option nennt das Wissen. Gesperrt mit Grund werden
  Optionen nur bei fehlenden Kosten (Vorräte, Medizin) und bei Ruf-Schwellen gezeigt, damit der Spieler
  die Regel lernt.
- Eigene Bereiche für **Ruf**, **Hauptziel** (gefundene Schlüssel) und **offene Fragen**.
- **Berichte von Kundschaftern** sind lesbar: Text plus strukturierte Hinweise. Keine Prozentzahlen;
  Erfahrung und Risiko zeigen sich in Worten.
- **Notizen und Markierungen** sind schnell anzulegen.
- **Basis-Bildschirm** mit Gruppe, Aufbruch, Basisaktionen, Auswertung, Völkern und Archiv.
- **Ehrlichkeit:** Keine verborgene Wahrheit in Tooltips, Farben oder Bildern. Entwickleransichten sind
  klar als solche erkennbar.
- **Rückschau** am Ende: wer dabei war, was man herausgefunden hat, was die Welt sich merkt und **was
  man verpasst hat**.
- Lesbarkeit: Bedeutung nie nur über Farbe, ausreichend große Schrift.

## 14. Szenentexte

- Orte, Begegnungen, Kontakte und Rückkehrszenen werden **im Stil eines Textadventures** beschrieben:
  kurz, sinnlich, zustandsabhängig und **ehrlich gegenüber dem Wissensstand**.
- Rhythmus: ankommen, Szene lesen, Hinweise und Unsicherheit bemerken, Vorgehen wählen, Ergebnis sehen,
  später zu einer Szene zurückkehren, die sich erinnert.
- Texte werden aus **Fragmenten mit Bedingungen** zusammengesetzt (Zustand, Wissen, Kontaktstatus,
  Rolle anwesend, Merker, Ruf).
- Schreibregeln:
  - zwei bis drei konkrete Sätze statt langer Erklärungen; ein Fragment trägt eine Beobachtung;
  - erst Sinneseindruck, dann sichtbarer Zustand, dann Unsicherheit;
  - keine Zahlen, keine Regelbegriffe, keine Aktionsnamen im Text;
  - nichts Unbekanntes benennen (Volk, Sprecher, Ursache, Zweck);
  - Deutungswörter („wirkt“, „offenbar“, „laut Bericht“), wenn etwas nicht direkt beobachtet ist;
  - nichts als unberührt beschreiben, was verändert wurde.

## 15. Bilder und Platzhalter

- Wichtige Kommunikation und Entdeckungen haben ein **Porträt, Szenenbild oder einen Platzhalter**.
- Bilder sind Darstellungsdaten. Sie beeinflussen keine Regeln und **verraten nie Unentdecktes**: Ein
  versiegeltes Tor zeigt das Tor, nicht was dahinter liegt.
- Jedes Bild hat einen **Rückfall**; fehlt ein Bild, erscheint ein Platzhalter mit Warnung im Log,
  nichts stürzt ab.
- Erst Platzhalter und erzeugte Bilder, finale Grafik erst, wenn die Kernschleife trägt.

---

# Teil C: Technik und Inhalte

## 16. Architektur

- **Unity 6.5 und C#**, Zielplattform PC.
- Drei Schichten:
  - `Game.Core`: reines C#, Spielzustand und Regeln, ohne Unity;
  - `Game.App`: Befehle, Anwendungsfälle, Laden der Daten;
  - Unity: Szenen, Prefabs, Oberfläche, Eingabe, Darstellung.
- **Keine Spielregeln in Unity** (Szenen, Prefabs, MonoBehaviours, Oberfläche, Shader). Unity liest
  Zustände, zeigt sie an und schickt Befehle.
- **Spieleraktionen laufen über Befehle.** Die Oberfläche ändert den Spielzustand nie direkt.
- Systeme erzeugen **Ereignisse** in einer Warteschlange; die Oberfläche zeigt sie nur an.
- **Weltwahrheit, Wissen und Spielernotizen** sind getrennte Zustände (Abschnitt 9).
- Inhalte sind **Daten**, nicht Code (Abschnitt 17).

## 17. Inhalte als Daten

- Alle Inhalte liegen als **JSON** mit Manifest, Schema-Version und **stabilen Kennungen** unter
  `UnityHexMapView/Assets/StreamingAssets/GameData/`.
- Texte sind über `textId` von den Regeln getrennt und lokalisiert; Deutsch ist Standard.
- Inhaltsarten: Orte (Archetyp, Variante, Modifier, Aktionen, Zustände), Völker (Regeln, Reaktionen,
  Vertreter, Ruf-Schwellen), Wissen und Beweise, Funde, Szenenfragmente, Bilder, und neu:
  **Geheimnisse** (Orte mit Platzbedingungen, Wissen, Spuren, Schlüssel), **Begegnungen**,
  **Fundort-Vorlagen und Fundstücke**, **Hauptziel** (Schlüssel, Enden).
- Ein **Validator** prüft Verweise und die Regeln dieses Konzepts: jede Erkenntnis an mindestens zwei
  Stellen, jeder Ort eines Geheimnisses mit mindestens zwei Spuren, jeder Schlüssel aus einem anderen
  Geheimnis, jede bemerkte Gelegenheit mit passender Aktion.
- **Erweiterbar:** Der erste Satz an Völkern, Haltungsprofilen, Fundstücken, Fundorten, Geheimnissen und
  Gefahren ist nur das MVP. Neue Einträge kommen als Daten dazu, ohne Codeänderung; Code kennt keine
  einzelnen Völker oder Fundstücke beim Namen.
- Geheimnisse werden zunächst **als JSON mit Validator** geschrieben; ein eigenes Werkzeug (Content
  Workbench) kommt später.

## 18. Speichern

- Gespeichert wird **in der Basis**; dazu ein unsichtbarer, automatischer Stand nach jeder
  abgeschlossenen Handlung, damit ein Absturz nichts kostet. Kein Laden mitten in der Expedition, um
  Entscheidungen zu wiederholen.
- Weltwahrheit, Wissen und Spielernotizen werden **getrennt gespeichert**. Beim Laden wird Wissen nie
  aus der aktuellen Weltwahrheit neu berechnet.
- Änderungen am Speicherformat brauchen eine Owner-Prüfung.

## 19. Tests und Werkzeuge

- Jede Änderung an `Game.Core` bekommt Tests. Kernlogik hängt nicht von manuellen Unity-Tests ab.
- Zufall entscheidet nie über das Vorankommen der Expedition (Abschnitt 3.2). Zufall in der Erzeugung
  und in der Entwicklung der Welt kommt aus dem Startwert der Welt und ist reproduzierbar.
- Der **Simulationsrunner** (Konsole und WPF) zeigt die verborgene Weltentwicklung und dient dem
  Balancing.
- Der **Text-Prototyp** bleibt Referenz für das gewünschte Spielgefühl.

---

# Teil D: Umfang

## 20. Vertical Slice

Der Text-Prototyp hat gezeigt, dass Wissen, Rollen, Ruf und Folgen ineinandergreifen. Der Vertical
Slice im Spiel muss das auf der echten Karte beweisen:

- zwei Geheimnisse mit mehreren Einstiegen (die Halven-Kette und das Mädchen im Moor), einige
  Begegnungen und erzeugte Fundorte;
- ein Hauptziel mit drei Schlüsseln, von denen zwei reichen;
- Gruppenwahl, Kundschafter, Tragkraft und Entfernungen so knapp, dass die Wahl wehtut;
- Ruf, der Handel und Gespräche öffnet;
- Speichern in der Basis.

Gelungen ist er, wenn Tester sagen:

- „Ich will wissen, wohin die nächste Spur führt.“
- „Ich hätte jemand anderen mitnehmen sollen.“
- „Ich habe verstanden, warum die Einwohner so reagiert haben, und mache es nächstes Mal anders.“
- „Meine Entscheidung hatte später eine Folge, die Sinn ergibt.“
- „Die nächste Expedition kam weiter, weil ich etwas herausgefunden hatte.“

## 21. Nicht-Ziele

Nicht im Vertical Slice und ohne eigene Entscheidung auch später nicht:

- 4X-Mechaniken, Eroberung, Armeen;
- Aufbau- oder Produktionswirtschaft in der Basis, große Technologiebäume;
- Kampfsystem oder Kampfbildschirm;
- Survival- und Crafting-Systeme;
- Mehrspieler, Mobilgeräte, Controller, WebGL;
- große Inhaltsbibliothek, finale Grafik und Ton vor tragfähiger Kernschleife;
- Jahreszeiten, tiefe Diplomatie, Fraktionskriege, nicht-menschliche Völker als eigenes System.

Später zu prüfen: automatische Neubewertung von Wegen nach Fehlschlägen, Teil-Rückkehr einer
Expedition mit verlorenen Aufzeichnungen, gekaufte Hinweise, Persönlichkeiten und Beziehungen von
Mitgliedern, Außenposten.

## 22. Noch offen

- **Setting und zentrales Geheimnis.** Der Vorschlag aus dem Prototyp (Abschnitt 11) ist nicht
  entschieden.
- Wer gründet die Basis, und wer ist der Spieler in der Welt?
- Welche weiteren Wirkungen Ruf haben soll (Abschnitt 5.3).
- Ob es Folgen hat, Fundstücke einer Fraktion an Händler zu verkaufen.
- Balancing: Plätze, Tragkraft, Entfernungen, Wissenspunkte, Preise, Dauer von Kundschafter-Missionen.
- Das genaue JSON-Format für Geheimnisse und die Validator-Regeln.
- Wie lang ein Durchlauf ungefähr sein soll.
