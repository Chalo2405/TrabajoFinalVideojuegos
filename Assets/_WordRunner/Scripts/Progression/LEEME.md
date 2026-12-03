# Scripts/Progression

Sistema de progresión (RF7): XP, niveles del jugador y monedas. Namespace `WordRunner.Progression`.

| Clase | Papel |
|---|---|
| `ProgressionConfig` (ScriptableObject) | XP por oración y por estrella, curva de XP por nivel, monedas por oración y por nivel |
| `XPSystem`, `RewardEconomy` | Lógica en C# puro (sujetos del Observer) |
| `RewardCalculator` | Recompensas de una oración y de un nivel (las usa el manager y la pantalla de resultados) |
| `ProgressionManager` | Escucha `SentenceAnalyzed` y `LevelCompleted`; publica `XPChanged`, `PlayerLeveledUp` y `CoinsChanged`. No referencia a la UI |
| `IProgressStore`, `PlayerPrefsProgressStore` | Persistencia (hoy PlayerPrefs, luego SQLite) |

La interfaz (`XPHud`, `LevelUpBanner`, `LevelCompleteScreen`) está en `Scripts/UI` y solo escucha eventos.
