# Expeditionsspiel (Arbeitstitel)

Ein Erkundungs- und Entscheidungsspiel in Unity 6.5 und C#. Eine Expedition folgt Spuren von Ort zu
Ort, trifft auf Einwohner mit eigenen Regeln und deckt Geheimnisse auf. Wissen ist der Fortschritt:
Wer mehr weiß, hat mehr Möglichkeiten.

## Dokumente

- `docs/kernkonzept.md`: das Spielkonzept, die einzige Quelle für Konzept, Darstellung, Architektur
  und Umfang.
- `docs/bestandsanalyse.md`: was vom vorhandenen Code passt, was umgebaut wird und in welcher
  Reihenfolge.
- `docs/beispielkette_halven.md`: die erste Geheimnis-Kette als ausgeschriebener Inhalt.
- `docs/archiv/`: frühere, abgelöste Konzepte und Pläne.
- `AGENTS.md`, `CLAUDE.md`: Arbeitsregeln für KI-Agenten.

## Aufbau

| Ordner | Inhalt |
| --- | --- |
| `src/Game.Core` | Spielzustand und Regeln in reinem C#, ohne Unity |
| `src/Game.App` | Befehle, Anwendungsfälle, Laden der Spieldaten |
| `src/WorldGen` | deterministischer Weltgenerator |
| `src/Game.Simulation.Runner`, `src/Game.Simulation.Wpf` | Simulationsrunner zum Testen und Balancing |
| `tests/Game.Tests` | Tests für Core und App |
| `UnityHexMapView/` | Unity-Projekt mit Darstellung und Oberfläche |
| `UnityHexMapView/Assets/StreamingAssets/GameData/` | alle Spielinhalte als JSON |

## Start

Das Unity-Projekt in `UnityHexMapView/` mit Unity 6.5 öffnen und die Szene
`Assets/Scenes/UnityHexMapView.unity` starten.

Tests (eigener Test-Runner):

```powershell
dotnet run --project tests/Game.Tests
```
