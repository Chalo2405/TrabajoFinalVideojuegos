# Fuentes

## Fredoka Bold (logo y títulos)
- **Origen:** repositorio oficial de Google Fonts, `ofl/fredoka` (https://github.com/google/fonts/tree/main/ofl/fredoka), archivo `Fredoka[wdth,wght].ttf` (fuente variable, 159 184 bytes, descargada el 2026-12-03).
- **Licencia:** SIL Open Font License 1.1, texto en `OFL-Fredoka.txt` (copyright 2016 The Fredoka Project Authors). La licencia permite usarla e incrustarla en el juego y redistribuirla junto con su licencia; no tiene nombre reservado.
- **Uso:** TextMeshPro no admite fuentes variables, así que `Fredoka-Bold.ttf` es la instancia estática `wght=700, wdth=100` obtenida de ese archivo con fontTools (`fontTools.varLib.instancer`, sin tocar los contornos). El asset TMP `Fredoka-Bold SDF.asset` se genera con **WordRunner → UI → 9. Crear fuente TMP de Fredoka** y queda enlazado en `Resources/UI/UITheme` (campo *Title Font*), que usan el logo «WordRunner» y los títulos de los menús.
- **Pendiente:** Nunito ExtraBold (texto y palabras de la guía visual) no está importada; el campo *Body Font* del UITheme sigue vacío (usa la fuente por defecto de TMP).
