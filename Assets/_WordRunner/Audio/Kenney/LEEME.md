# Sonidos de Kenney (CC0)

Packs oficiales de **Kenney** (https://kenney.nl), licencia **Creative Commons CC0 1.0** (dominio público; no exige atribución, aunque se agradece):

| Pack | Página |
|---|---|
| Interface Sounds (100 archivos `.ogg`) | https://kenney.nl/assets/interface-sounds |
| Impact Sounds (130 archivos `.ogg`) | https://kenney.nl/assets/impact-sounds |

## Estado: pendiente de importar

Kenney sirve sus descargas mediante un enlace firmado que solo entrega el navegador del usuario (peticiones automáticas reciben 403), y el navegador integrado del entorno de desarrollo no guarda archivos en disco, así que los clips **todavía no están en esta carpeta**. Mientras tanto el juego usa los `sfx_*.wav` generados (`Audio/Generated`).

## Cómo importarlos (1 minuto)

1. Descarga los dos `.zip` desde las páginas anteriores (botón *Download* → *Continue without donating*) a una carpeta, por ejemplo Descargas.
2. En Unity: **WordRunner → UI → 11. Importar sonidos de Kenney (.zip)** y elige esa carpeta. Copia a esta carpeta solo los clips que usa el juego, guarda las licencias (`License_interface.txt`, `License_impact.txt`) y los asigna al `UITheme` y al `FeedbackManager` de las escenas (también se puede repetir con **… 8. Asignar sonidos de Kenney**).
3. Haz commit de esta carpeta con sus `.meta`.

## Clips que se usan

| Uso | Clip | Pack |
|---|---|---|
| Mover el foco | `tick_001` | Interface |
| Confirmar | `click_002` | Interface |
| Volver / rechazar | `back_001` | Interface |
| Cada estrella | `pluck_001` | Interface |
| Cuenta de monedas | `tick_002` | Interface |
| Subir de nivel | `confirmation_003` | Interface |
| Oración correcta | `confirmation_001` | Interface |
| WrongOrder (swap) | `switch_001` | Interface |
| MissingWord (grave, `pitch` 0.55) | `impactSoft_heavy_000` | Impact |
| ExtraWord (pop, `pitch` 1.4) | `impactSoft_medium_000` | Impact |
