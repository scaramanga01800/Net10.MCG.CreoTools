# VOpt 2E : chargement des 13 tables SAP et qualité de MARC (pilote)

- **Base :** SAP-From-Snowflake sur FRD1-SQL-D1 (DEV), schéma `dbo`, collation `SQL_Latin1_General_CP850_BIN2`.
- **Mode :** lecture seule. La connexion utilise `ApplicationIntent=ReadOnly` et n'exécute que des `SELECT` agrégés (COUNT, COUNT DISTINCT, MIN, MAX, LEN).
- **Sonde :** temporaire, placée hors dépôt (`%TEMP%\SapHupLoadProbe`). Aucune valeur individuelle n'a été affichée et le code applicatif n'a pas été modifié.
- **Tables exclues :** DT_SAP_ORDER_NUMBER, DT_SAP_PP_PRODUCTION_ORDER_COMPONENT, DT_SAP_RESERVATION, DT_SAP_MATERIAL_TEXT.
- **Limite :** les données Oracle n'ont pas été lues. La comparaison avec Oracle repose sur le code et le mapping, pas sur une lecture des deux bases.

**Conclusion : MARC est recommandé comme pilote, avec un GO conditionnel pour un futur socle `SapHupSqlDbContext` en lecture seule.**

## A. Chargement des 13 tables

| SAP | Table SQL Server | Lignes | Clés distinctes (index) | Valeurs distinctes par colonne d'index |
|---|---|---:|---:|---|
| EBAN | DT_SAP_PURCHASE_REQUISITION | 275 360 | 275 360 | PR 271 788 / ITEM 163 |
| EBKN | DT_SAP_PURCHASE_REQUISITION_ACCOUNT | 547 201 | 547 201 | PR 315 537 / ITEM 294 |
| EKKO | DT_SAP_PURCHASING_DATA_HEADER_LEVEL | 1 252 978 | 1 252 978 | DOC 1 252 978 |
| EKPO | DT_SAP_PURCHASING_DATA_ITEM_LEVEL | 5 004 781 | 5 004 781 | DOC 1 251 771 / ITEM 6 890 |
| EKKN | DT_SAP_PURCHASING_DATA_ACCOUNT_LEVEL | **114** | 114 | DOC 87 / ITEM 5 |
| EKBE | DT_SAP_PURCHASE_DOCUMENT_HISTORY | **0** | 0 | — |
| LFA1 | DT_SAP_VENDOR | **0** | 0 | — |
| LFB1 | DT_SAP_VENDOR_TO_COMPANY_CODE | 32 845 | 32 845 | SUPPLIER 29 765 / BUKRS 50 |
| AEOI | DT_SAP_OBJECT_MANAGEMENT_RECORDS_FOR_CHANGE_MASTER | 405 985 | 405 985 (OBJECT+CHANGE) | OBJECT 272 602 / CHANGE 17 283 |
| MARA | DT_SAP_MATERIAL | 1 098 317 | **1 098 295** | 22 MATERIAL en double |
| MARC | DT_SAP_MATERIAL_PLANT | 7 715 646 | 7 715 646 | MATERIAL 1 041 490 / PLANT 50 |
| MBEW | DT_SAP_MATERIAL_VALUATION | 5 428 403 | 5 428 403 | MATNR 957 835 / BWKEY 50 |
| MVER | DT_SAP_MATERIAL_CONSUMPTION | 3 621 641 | 1 807 408 (MATNR+WERKS+GJAHR) | 291 897 / 44 / 18 |

- **Tables vides :** EKBE et LFA1.
- **Table presque vide :** EKKN, avec 114 lignes.
- **MVER :** le triplet indexé n'est pas unique. La clé SAP inclut aussi la période ou le type, donc ce triplet n'est pas une clé.

## B. Qualité de MARC (DT_SAP_MATERIAL_PLANT)

| Contrôle | MATERIAL | PLANT |
|---|---|---|
| NULL / vides / espaces au début ou en fin | 0 / 0 / 0 | 0 / 0 / 0 |
| Minuscules | 0 | 0 |
| Longueur | 1 à 18, avec une concentration à 8 (5,5 M) et 10 (2,9 M) | toujours 4 |
| Valeurs numériques | 5 374 037 | 7 715 646 |
| Numériques avec zéro en tête | 2 245 289 (surtout en longueur 8) | 0 |
| Remplissage SAP interne sur 18 chiffres | **absent** : les zéros en tête sont conservés tels que saisis, sans complément jusqu'à 18 | — |

- **Doublons sur (MATERIAL, PLANT) :** 0 clé en double et 0 ligne complète en double.
- **Valeurs distinctes de PLANT :** 50.
- **MAINTENANCE_STATUS (PSTAT) :** 0 % NULL, 0 vide, longueur maximale de 10.
- **INSPECTION_SETUP (QMATV) :** **77,8 % NULL** (6 001 250 lignes), 0 vide, une seule valeur non NULL. Une valeur vide côté SAP est donc chargée en NULL.
- **PROCUREMENT_TYPE (BESKZ) :** 23,5 % NULL et 3 valeurs. Cette colonne n'est pas utilisée par la méthode pilote.

## C. Qualité d'AEOI (méthode de repli)

| Contrôle | OBJECT | REVISION_LEVEL | CHANGE_NUMBER |
|---|---|---|---|
| NULL / vides / espaces / minuscules | 0/0/0/0 | **80 584 NULL (19,8 %)** /0/0/0 | 0/0/0/0 |
| Longueur | 3 à 18 | 1 à 2 | 7 à 12 |
| Numériques (dont zéro en tête) | 244 383 (4 513) | 0 | 249 740 (3 545) |

- **Formes de OBJECT :**
  - Numériques de 8 caractères : environ 190 000.
  - Formes de 10 caractères commençant par une lettre et contenant un tiret : environ 140 000.
  - 79 valeurs contiennent un espace interne. Aucun complément à 18 caractères n'est appliqué.
- **Doublons :**
  - (OBJECT, CHANGE_NUMBER) : 0.
  - (OBJECT, CHANGE_NUMBER, REVISION_LEVEL) : 0.
  - (OBJECT, REVISION_LEVEL) : 1 941 clés pour 3 922 lignes, avec au plus 5 occurrences. Ce cas est possible si plusieurs changements portent la même révision ou si la révision est NULL.

## D. Couverture des jointures (nombre d'orphelins)

| Jointure | Gauche sans droite | Droite sans gauche | Formats des colonnes de jointure |
|---|---:|---:|---|
| EBAN → EBKN | 265 540 / 275 360 | **537 381 / 547 201** | Compatibles : longueurs 10 et 5, zéros en tête des deux côtés |
| EKKO → EKPO | 1 224 | 21 | Compatibles : longueur 7 à 10, pas de zéro en tête |
| EKPO → EKKN | 5 004 667 | 0 | Compatibles, mais EKKN est presque vide |
| EKPO → EKBE | 5 004 781 | 0 | EKBE est vide |
| MARC → MBEW | 2 287 243 | 0 | Compatibles : longueur 1 à 18, zéros en tête des deux côtés, PLANT/BWKEY sur 4 caractères |
| MARC → MVER | 7 245 219 | 0 | Compatibles |
| MARA → MARC | 56 805 | 0 | Compatibles |

- **MARA, MARC, MBEW et MVER sont cohérentes :** les tables dépendantes n'ont aucun orphelin.
- **EBAN et EBKN se recoupent mal :** 98 % des lignes EBKN n'ont pas d'EBAN correspondant. Les deux tables ont probablement été extraites sur des périmètres différents. Ce point doit être vérifié avec l'équipe Snowflake.

## E. Compatibilité des clés d'entrée (`GetListMaterialMasterViewsByPlantAsync`)

Le code se trouve dans `SapHupService.cs`, lignes 516 à 535.

- **Filtre :** `materials.Contains(marc.Matnr)`, c'est-à-dire une égalité exacte de type `IN`.
- **Normalisation :** aucune. Le code n'applique ni `Trim`, ni conversion en majuscules, ni ajout ou suppression de zéros.
- **Projection :** PART = MATNR, PLANT = WERKS, VIEWS = PSTAT, ISQUALITYVIEW = QMATV. Toutes les propriétés du DTO sont des `string?`.
- **Ordre :** aucun.
- **Gestion des NULL :** aucune côté code. Les valeurs NULL sont transmises telles quelles au DTO.
- **Appelant :** `PurchaseOrderFollowUpViewModel` (ligne 2805) passe directement les numéros de pièce Windchill, sans les transformer.

Compatibilité avec les données SQL Server :

- **Format des numéros de pièce :** les numéros SQL Server sont dans le format externe, avec les zéros saisis et sans complément à 18. Ce format correspond à des numéros de pièce Windchill passés bruts. **Compatible.**
- **Casse :** la collation `CP850_BIN2` tient compte de la casse, et les données ne contiennent aucune minuscule. Une entrée en minuscules ne trouverait rien, exactement comme avec Oracle. **Pas de régression.**
- **Espaces :** les données n'en contiennent pas. SQL Server ignore les espaces en fin de chaîne lors d'une comparaison `=`, ce qui le rend légèrement plus tolérant qu'Oracle.
- **Différence de comportement à vérifier :** un QMATV vide est chargé en NULL. Si Oracle renvoyait un espace ou une chaîne vide, l'appelant recevra désormais NULL. Il faut vérifier que le code consommateur ne teste pas `== ""` ou `== " "`.

**Pour AEOI :** la méthode trie avec `OrderBy(REVISION)`. SQL Server place les NULL en premier, alors qu'Oracle les place en dernier en tri ascendant. Avec 19,8 % de révisions NULL, l'ordre renvoyé changera de façon visible.

## F. Statut par méthode

| Méthode ou famille | Statut | Justification |
|---|---|---|
| `GetListMaterialMasterViewsByPlant(Async)` (MARC) | **READY** | Mapping FOURNI, données chargées et propres, aucun doublon de clé, format d'entrée compatible. Seule réserve : QMATV NULL. |
| `GetListMaterialMasterRevision(Async)` (AEOI) | **PARTIAL** | Données propres et 0 doublon (OBJECT, CHANGE), mais 19,8 % de REVISION NULL et un ordre des NULL différent d'Oracle. |
| Méthodes MARA / MBEW / MVER | **PARTIAL** | Données chargées et jointures cohérentes, mais 22 doublons MATERIAL dans MARA et code non analysé dans cette passe. |
| Méthodes EKKO / EKPO | **PARTIAL** | Données chargées, presque aucun orphelin, formats compatibles, mais code non analysé dans cette passe. |
| Méthodes EBAN / EBKN | **PARTIAL** | Données chargées, mais 98 % de non-correspondances entre les deux tables. |
| Méthodes dépendant d'EKKN | **BLOCKED** | Seulement 114 lignes. |
| Méthodes dépendant d'EKBE | **BLOCKED** | Table vide. |
| Méthodes Vendor (LFA1) | **BLOCKED** | DT_SAP_VENDOR vide (confirmé depuis VOpt 2C). |
| Méthodes ECO | **BLOCKED** | Vues ou tables absentes. |

**Colonnes passées de FOURNI à CONFIRMÉ (validées sur les données) :**

- MARC.MATNR → MATERIAL
- MARC.WERKS → PLANT
- MARC.PSTAT → MAINTENANCE_STATUS
- MARC.QMATV → INSPECTION_SETUP (confirmée, avec une réserve sur les NULL)
- AEOI.OBJKT → OBJECT
- AEOI.AENNR → CHANGE_NUMBER
- AEOI.REVLV → REVISION_LEVEL (confirmée, avec une réserve sur les NULL)

Toutes les autres colonnes restent FOURNI (fichier).

## G. Recommandation

**Pilote retenu :** `GetListMaterialMasterViewsByPlantAsync` (MARC → DT_SAP_MATERIAL_PLANT). AEOI reste la méthode de repli.

**GO conditionnel** pour créer le socle `SapHupSqlDbContext` : lecture seule, `HasNoKey`, `AsNoTracking`, configuration DEV externe, limité à l'entité MARC. Trois conditions :

1. Déclarer explicitement la collation BIN2 et les longueurs `nvarchar` réelles. Ne pas déclarer de clé ou d'unicité.
2. Accepter, ou faire valider par l'équipe métier, QMATV NULL à la place d'une valeur vide.
3. Ne mettre aucune autre famille dans le socle tant que les tables EKBE, LFA1 et EKKN sont vides ou partielles et que l'écart EBAN/EBKN n'est pas expliqué.

**Test manuel suggéré :** exécuter `GetListMaterialMasterViewsByPlant` avec le même lot de numéros sur Oracle DEV et SQL Server DEV, puis comparer le nombre de lignes par matériau et la distribution de VIEWS et ISQUALITYVIEW.
