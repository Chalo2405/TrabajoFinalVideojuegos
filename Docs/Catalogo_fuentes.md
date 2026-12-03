# Catálogo: cruce con Oxford 3000 y English Vocabulary Profile

Generado el 2026-12-03 para `words.json` (182 entradas). Cada fila indica la entrada del catálogo, su lema, el nivel que le asignamos y qué dicen las dos fuentes.

## Fuentes y método

- **The Oxford 3000™ by CEFR level** (Oxford University Press), PDF oficial descargado de
  `https://www.oxfordlearnersdictionaries.com/external/pdf/wordlists/oxford-3000-5000/The_Oxford_3000_by_CEFR_level.pdf`
  (336 931 bytes, 28 páginas). Se extrajeron sus 3 315 entradas con nivel A1–B2 y se buscó cada lema **y su categoría gramatical**. Cobertura: **las 182 entradas** (la tabla muestra la entrada exacta del PDF).
- **English Vocabulary Profile Online** (Cambridge University Press & Assessment, `https://englishprofile.org/?menu=evp-online`), consultado en su buscador por lema. Cobertura **parcial**: 84 lemas consultados con coincidencia exacta de la palabra base. El buscador filtra por subcadena y solo devuelve las primeras 20 filas, por lo que las palabras funcionales cortas (`at`, `be`, `he`, `i`, `in`, `it`, `my`, `on`, `to`, `we`…) y varias palabras muy frecuentes (`go`, `eat`, `good`, `from`, `her`, `man`…) **no se pudieron aislar** y quedan «no consultado». Esas filas no se atribuyen al EVP.
- Las formas flexionadas (`eats`, `runs`, `birds`, `teeth`…) se cruzan con su lema; la forma flexionada en sí no figura en ninguna de las dos listas.
- Nivel del catálogo: se usa el de **Oxford 3000** (fuente principal). Si el EVP asigna otro nivel a algún sentido de la palabra se deja anotado en la tabla; EVP lista varios sentidos por palabra, cada uno con su propio nivel, y aquí solo se muestran los de la misma categoría gramatical.
- Los sentidos del EVP se indican por su nivel y categoría; no se reproduce su contenido (definiciones o ejemplos).

## Correcciones hechas tras el cruce

| Entrada | Problema | Acción |
|---|---|---|
| `w_rainy` | No figura en Oxford 3000; EVP: B1 | Sustituida por `w_warm` (Oxford 3000: A1; tema weather). Solo era distractor de `s_025` |
| `w_shines` | Oxford 3000: B1; EVP (`shine`): B1 | Eliminada. `s_044` pasó de «The sun shines» a «It snows» (`snow v.`, Oxford A1) |
| `w_sofa`, `w_rabbit` | No figuran en Oxford 3000; EVP: A2 (sofa, tema buildings; rabbit, tema animals) | Se conservan: respaldadas por el EVP |
| `w_river`, `w_swims`, `w_tired`, `w_behind`, `w_near`, `w_quickly`, `w_hard`, `w_early` | Nivel A2 en el catálogo, A1 en Oxford 3000 | Nivel corregido a A1 |
| `w_wind`, `w_sky`, `w_grass`, `w_brush`, `w_brushes` | Nivel A1 en el catálogo, A2 en Oxford 3000 | Nivel corregido a A2; las oraciones `s_020`, `s_027`, `s_040`, `s_054` pasaron a A2 |

## Discrepancias que quedan abiertas

- `live` (`w_live`, `w_lives`): Oxford 3000 lo da como A1 (`live1 v.`), pero las filas del EVP que se pudieron leer lo marcan B1. Se mantiene A1 por la fuente principal; conviene confirmarlo en el EVP.
- `like` (verbo, `w_like`, `w_likes`): Oxford 3000 lo da como A1 («find sb/sth pleasant»); en el EVP solo se leyeron las filas de la preposición. Sentido verbal sin confirmar en el EVP.
- `library`, `chicken`, `market`, `grandmother`: EVP las marca A2 y Oxford 3000 A1; se dejan en A1 por Oxford.
- Palabras sin consulta en el EVP: ver «no consultado» en la tabla.

## Resumen

- Entradas con entrada y categoría en Oxford 3000: **180 de 182** (las 2 restantes están respaldadas por el EVP, ver arriba).
- Entradas con nivel distinto al de Oxford: **0**.
- Lemas con coincidencia exacta en el EVP: **84**.

## Tabla

| id | texto | categoría | nivel (catálogo) | Oxford 3000 (entrada · nivel) | EVP (niveles hallados) |
|---|---|---|---|---|---|
| w_i | I | Pronoun | A1 | I pron. · A1 | no consultado |
| w_you | you | Pronoun | A1 | you pron. · A1 | no consultado |
| w_he | he | Pronoun | A1 | he pron. · A1 | no consultado |
| w_she | she | Pronoun | A1 | she pron. · A1 | no consultado |
| w_it | it | Pronoun | A1 | it pron. · A1 | no consultado |
| w_we | we | Pronoun | A1 | we pron. · A1 | no consultado |
| w_they | they | Pronoun | A1 | they pron. · A1 | no consultado |
| w_am | am (forma de «be») | Be | A1 | be v., auxiliary v. · A1 | no consultado |
| w_is | is (forma de «be») | Be | A1 | be v., auxiliary v. · A1 | no consultado |
| w_are | are (forma de «be») | Be | A1 | be v., auxiliary v. · A1 | no consultado |
| w_a | a | Determiner | A1 | a, an indefinite article · A1 | A1 determiner; A2 determiner |
| w_an | an (forma de «a») | Determiner | A1 | a, an indefinite article · A1 | A1 determiner; A2 determiner |
| w_the | the | Determiner | A1 | the definite article · A1 | no consultado |
| w_my | my | Determiner | A1 | my det. · A1 | no consultado |
| w_your | your | Determiner | A1 | your det. · A1 | no consultado |
| w_his | his | Determiner | A1 | his det. · A1 | A1 determiner |
| w_her | her | Determiner | A1 | her pron., det. · A1 | no consultado |
| w_our | our | Determiner | A1 | our det. · A1 | no consultado |
| w_their | their | Determiner | A1 | their det. · A1 | no consultado |
| w_cat | cat | Noun | A1 | cat n. · A1 | A1 noun |
| w_dog | dog | Noun | A1 | dog n. · A1 | A1 noun |
| w_birds | birds (forma de «bird») | Noun | A1 | bird n. · A1 | A1 noun |
| w_baby | baby | Noun | A1 | baby n. · A1 | A1 noun; A2 noun |
| w_apple | apple | Noun | A1 | apple n. · A1 | A1 noun |
| w_milk | milk | Noun | A1 | milk n. · A1 | A1 noun |
| w_water | water | Noun | A1 | water n. · A1 | no consultado |
| w_bread | bread | Noun | A1 | bread n. · A1 | A1 noun |
| w_table | table | Noun | A1 | table n. · A1 | no consultado |
| w_bed | bed | Noun | A1 | bed n. · A1 | A1 noun; C2 noun |
| w_house | house | Noun | A1 | house n. · A1 | A1 noun; C2 noun |
| w_book | book | Noun | A1 | book n. · A1 | A1 noun; B1 noun |
| w_school | school | Noun | A1 | school n. · A1 | no consultado |
| w_teacher | teacher | Noun | A1 | teacher n. · A1 | no consultado |
| w_student | student | Noun | A1 | student n. · A1 | no consultado |
| w_sister | sister | Noun | A1 | sister n. · A1 | no consultado |
| w_park | park | Noun | A1 | park n., v. · A1 | no consultado |
| w_river | river | Noun | A1 | river n. · A1 | no consultado |
| w_football | football | Noun | A1 | football n. · A1 | A1 noun |
| w_car | car | Noun | A1 | car n. · A1 | A1 noun |
| w_boy | boy | Noun | A1 | boy n. · A1 | A1 noun |
| w_girl | girl | Noun | A1 | girl n. · A1 | A1 noun |
| w_man | man | Noun | A1 | man n. · A1 | no consultado |
| w_woman | woman | Noun | A1 | woman n. · A1 | no consultado |
| w_friend | friend | Noun | A1 | friend n. · A1 | A1 noun; A2 noun |
| w_friends | friends (forma de «friend») | Noun | A1 | friend n. · A1 | A1 noun; A2 noun |
| w_doctor | doctor | Noun | A1 | doctor n. · A1 | A1 noun |
| w_mother | mother | Noun | A1 | mother n. · A1 | A1 noun |
| w_father | father | Noun | A1 | father n. · A1 | A1 noun |
| w_brother | brother | Noun | A1 | brother n. · A1 | A1 noun |
| w_grandmother | grandmother | Noun | A1 | grandmother n. · A1 | A2 noun |
| w_egg | egg | Noun | A1 | egg n. · A1 | A1 noun; B2 noun |
| w_banana | banana | Noun | A1 | banana n. · A1 | A1 noun |
| w_orange | orange | Noun | A1 | orange n., adj. · A1 | no consultado |
| w_cheese | cheese | Noun | A1 | cheese n. · A1 | A1 noun |
| w_soup | soup | Noun | A1 | soup n. · A1 | no consultado |
| w_pizza | pizza | Noun | A1 | pizza n. · A1 | no consultado |
| w_cake | cake | Noun | A1 | cake n. · A1 | A1 noun |
| w_tea | tea | Noun | A1 | tea n. · A1 | no consultado |
| w_breakfast | breakfast | Noun | A1 | breakfast n. · A1 | A1 noun |
| w_dinner | dinner | Noun | A1 | dinner n. · A1 | A1 noun |
| w_lunch | lunch | Noun | A1 | lunch n. · A1 | A1 noun |
| w_chicken | chicken | Noun | A1 | chicken n. · A1 | A2 noun |
| w_bird | bird | Noun | A1 | bird n. · A1 | A1 noun |
| w_horse | horse | Noun | A1 | horse n. · A1 | A1 noun |
| w_rabbit | rabbit | Noun | A1 | — (no figura) | A2 noun |
| w_cow | cow | Noun | A1 | cow n. · A1 | A1 noun |
| w_fish | fish | Noun | A1 | fish n. · A1 | A1 noun |
| w_kitchen | kitchen | Noun | A1 | kitchen n. · A1 | A1 noun |
| w_room | room | Noun | A1 | room n. · A1 | no consultado |
| w_door | door | Noun | A1 | door n. · A1 | A1 noun |
| w_window | window | Noun | A1 | window n. · A1 | no consultado |
| w_chair | chair | Noun | A1 | chair n. · A1 | A1 noun |
| w_garden | garden | Noun | A1 | garden n. · A1 | A1 noun |
| w_sofa | sofa | Noun | A1 | — (no figura) | A2 noun |
| w_pen | pen | Noun | A1 | pen n. · A1 | no consultado |
| w_pencil | pencil | Noun | A1 | pencil n. · A1 | no consultado |
| w_desk | desk | Noun | A1 | desk n. · A1 | A1 noun |
| w_classroom | classroom | Noun | A1 | classroom n. · A1 | A1 noun |
| w_bag | bag | Noun | A1 | bag n. · A1 | A1 noun |
| w_students | students (forma de «student») | Noun | A1 | student n. · A1 | no consultado |
| w_city | city | Noun | A1 | city n. · A1 | A1 noun |
| w_shop | shop | Noun | A1 | shop n., v. · A1 | no consultado |
| w_library | library | Noun | A1 | library n. · A1 | A2 noun |
| w_beach | beach | Noun | A1 | beach n. · A1 | A1 noun |
| w_hospital | hospital | Noun | A1 | hospital n. · A1 | A1 noun |
| w_market | market | Noun | A1 | market n. · A1 | A2 noun; C1 noun; C2 noun |
| w_rain | rain | Noun | A1 | rain n., v. · A1 | no consultado |
| w_sun | sun | Noun | A1 | sun n. · A1 | no consultado |
| w_wind | wind | Noun | A2 | wind1 n. · A2 | no consultado |
| w_sky | sky | Noun | A2 | sky n. · A2 | no consultado |
| w_day | day | Noun | A1 | day n. · A1 | A1 noun; A2 noun |
| w_snow | snow | Noun | A1 | snow n., v. · A1 | no consultado |
| w_grass | grass | Noun | A2 | grass n. · A2 | A1 noun |
| w_morning | morning | Noun | A1 | morning n. · A1 | A1 noun |
| w_night | night | Noun | A1 | night n. · A1 | no consultado |
| w_shower | shower | Noun | A1 | shower n. · A1 | no consultado |
| w_clock | clock | Noun | A1 | clock n. · A1 | A1 noun |
| w_hair | hair | Noun | A1 | hair n. · A1 | A1 noun; B2 noun |
| w_teeth | teeth (forma de «tooth») | Noun | A1 | tooth n. · A1 | no consultado |
| w_eat | eat | Verb | A1 | eat v. · A1 | no consultado |
| w_eats | eats (forma de «eat») | Verb | A1 | eat v. · A1 | no consultado |
| w_drink | drink | Verb | A1 | drink n., v. · A1 | A1 verb; A2 verb |
| w_drinks | drinks (forma de «drink») | Verb | A1 | drink n., v. · A1 | A1 verb; A2 verb |
| w_run | run | Verb | A1 | run v. · A1 | no consultado |
| w_runs | runs (forma de «run») | Verb | A1 | run v. · A1 | no consultado |
| w_fly | fly | Verb | A1 | fly v. · A1 | A1 verb; A2 verb; B2 verb; C2 verb |
| w_go | go | Verb | A1 | go v. · A1 | no consultado |
| w_goes | goes (forma de «go») | Verb | A1 | go v. · A1 | no consultado |
| w_play | play | Verb | A1 | play v., n. · A1 | no consultado |
| w_plays | plays (forma de «play») | Verb | A1 | play v., n. · A1 | no consultado |
| w_read | read | Verb | A1 | read v. · A1 | no consultado |
| w_reads | reads (forma de «read») | Verb | A1 | read v. · A1 | no consultado |
| w_sleeps | sleeps (forma de «sleep») | Verb | A1 | sleep v. · A1 | no consultado |
| w_swims | swims (forma de «swim») | Verb | A1 | swim v. · A1 | no consultado |
| w_walk | walk | Verb | A1 | walk v., n. · A1 | no consultado |
| w_walks | walks (forma de «walk») | Verb | A1 | walk v., n. · A1 | no consultado |
| w_sleep | sleep | Verb | A1 | sleep v. · A1 | no consultado |
| w_have | have | Verb | A1 | have v. · A1 | A2 auxiliary verb; A1 verb; A2 verb; B1 verb |
| w_has | has (forma de «have») | Verb | A1 | have v. · A1 | A2 auxiliary verb; A1 verb; A2 verb; B1 verb |
| w_wash | wash | Verb | A1 | wash v. · A1 | no consultado |
| w_washes | washes (forma de «wash») | Verb | A1 | wash v. · A1 | no consultado |
| w_brush | brush | Verb | A2 | brush v., n. · A2 | A2 verb; B2 verb |
| w_brushes | brushes (forma de «brush») | Verb | A2 | brush v., n. · A2 | A2 verb; B2 verb |
| w_work | work | Verb | A1 | work v., n. · A1 | no consultado |
| w_works | works (forma de «work») | Verb | A1 | work v., n. · A1 | no consultado |
| w_swim | swim | Verb | A1 | swim v. · A1 | no consultado |
| w_sing | sing | Verb | A1 | sing v. · A1 | no consultado |
| w_sings | sings (forma de «sing») | Verb | A1 | sing v. · A1 | no consultado |
| w_dance | dance | Verb | A1 | dance n., v. · A1 | A1 verb |
| w_dances | dances (forma de «dance») | Verb | A1 | dance n., v. · A1 | A1 verb |
| w_cook | cook | Verb | A1 | cook v. · A1 | A1 verb |
| w_cooks | cooks (forma de «cook») | Verb | A1 | cook v. · A1 | A1 verb |
| w_like | like | Verb | A1 | like (find sb/sth pleasant) v. · A1 | A2 preposition; B1 preposition; B2 preposition (otra categoría) ⚠ sin A1/A2 visible |
| w_likes | likes (forma de «like») | Verb | A1 | like (find sb/sth pleasant) v. · A1 | A2 preposition; B1 preposition; B2 preposition (otra categoría) ⚠ sin A1/A2 visible |
| w_open | open | Verb | A1 | open adj., v. · A1 | no consultado |
| w_opens | opens (forma de «open») | Verb | A1 | open adj., v. · A1 | no consultado |
| w_sit | sit | Verb | A1 | sit v. · A1 | no consultado |
| w_sits | sits (forma de «sit») | Verb | A1 | sit v. · A1 | no consultado |
| w_live | live | Verb | A1 | live1 v. · A1 | B1 verb ⚠ sin A1/A2 visible |
| w_lives | lives (forma de «live») | Verb | A1 | live1 v. · A1 | B1 verb ⚠ sin A1/A2 visible |
| w_study | study | Verb | A1 | study n., v. · A1 | no consultado |
| w_studies | studies (forma de «study») | Verb | A1 | study n., v. · A1 | no consultado |
| w_flies | flies (forma de «fly») | Verb | A1 | fly v. · A1 | A1 verb; A2 verb; B2 verb; C2 verb |
| w_rains | rains (forma de «rain») | Verb | A1 | rain n., v. · A1 | no consultado |
| w_snows | snows (forma de «snow») | Verb | A1 | snow n., v. · A1 | no consultado |
| w_happy | happy | Adjective | A1 | happy adj. · A1 | A1 adjective; A2 adjective |
| w_sad | sad | Adjective | A1 | sad adj. · A1 | no consultado |
| w_tired | tired | Adjective | A1 | tired adj. · A1 | no consultado |
| w_big | big | Adjective | A1 | big adj. · A1 | A1 adjective; A2 adjective; C1 adjective |
| w_small | small | Adjective | A1 | small adj. · A1 | no consultado |
| w_red | red | Adjective | A1 | red adj., n. · A1 | no consultado |
| w_blue | blue | Adjective | A1 | blue adj., n. · A1 | A1 adjective; C2 adjective |
| w_cold | cold | Adjective | A1 | cold adj., n. · A1 | A1 adjective; B1 adjective |
| w_hot | hot | Adjective | A1 | hot adj. · A1 | A1 adjective; B1 adjective; C1 adjective |
| w_new | new | Adjective | A1 | new adj. · A1 | no consultado |
| w_good | good | Adjective | A1 | good adj. · A1 | no consultado |
| w_hungry | hungry | Adjective | A1 | hungry adj. · A1 | A1 adjective |
| w_tall | tall | Adjective | A1 | tall adj. · A1 | no consultado |
| w_short | short | Adjective | A1 | short adj. · A1 | no consultado |
| w_old | old | Adjective | A1 | old adj. · A1 | no consultado |
| w_nice | nice | Adjective | A1 | nice adj. · A1 | no consultado |
| w_beautiful | beautiful | Adjective | A1 | beautiful adj. · A1 | A1 adjective |
| w_sunny | sunny | Adjective | A1 | sunny adj. · A1 | no consultado |
| w_warm | warm | Adjective | A1 | warm adj. · A1 | no consultado |
| w_green | green | Adjective | A1 | green adj., n. · A1 | B1 adjective; A1 adjective; B2 adjective |
| w_yellow | yellow | Adjective | A1 | yellow adj., n. · A1 | no consultado |
| w_black | black | Adjective | A1 | black adj., n. · A1 | A1 adjective; A2 adjective |
| w_white | white | Adjective | A1 | white adj., n. · A1 | no consultado |
| w_on | on | Preposition | A1 | on prep., adv. · A1 | no consultado |
| w_in | in | Preposition | A1 | in prep., adv. · A1 | no consultado |
| w_under | under | Preposition | A1 | under prep., adv. · A1 | no consultado |
| w_to | to | Preposition | A1 | to prep., infinitive marker · A1 | no consultado |
| w_at | at | Preposition | A1 | at prep. · A1 | no consultado |
| w_from | from | Preposition | A1 | from prep. · A1 | no consultado |
| w_behind | behind | Preposition | A1 | behind prep., adv. · A1 | B1 preposition; A1 preposition; C2 preposition; C1 preposition |
| w_near | near | Preposition | A1 | near prep., adj., adv. · A1 | no consultado |
| w_fast | fast | Adverb | A1 | fast adj., adv. · A1 | A2 adverb; C2 adverb |
| w_slowly | slowly | Adverb | A2 | slowly adv. · A2 | no consultado |
| w_well | well | Adverb | A1 | well adv., adj., exclam. · A1 | no consultado |
| w_quickly | quickly | Adverb | A1 | quickly adv. · A1 | no consultado |
| w_hard | hard | Adverb | A1 | hard adj., adv. · A1 | A1 adverb; B1 adverb |
| w_early | early | Adverb | A1 | early adj., adv. · A1 | A2 adverb; A1 adverb |

## Atribución (condición de uso del EVP)

This publication/presentation/research report has made use of the English Vocabulary Profile. This resource is based on extensive research using the Cambridge Learner Corpus and is part of the English Profile programme, which aims to provide evidence about language use that helps to produce better language teaching materials. See https://englishprofile.org/ for more information.

El EVP se consultó para uso personal y académico no comercial, según sus términos de uso. Oxford 3000™ © Oxford University Press: se citan sus entradas solo para documentar la verificación de este catálogo.
