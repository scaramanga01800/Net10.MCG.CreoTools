# VOpt 2B : croisement du mapping Oracle avec SQL Server DEV

| Élément | Valeur |
|---|---|
| Mode | Analyse en lecture seule |
| Projet | MCG.CommonLib.DataBaseAccess |
| Services | `ISapHupService`, `ISapHupBatchService` |
| Base cible | `SAP-From-Snowflake` sur `FRD1-SQL-D1` (DEV) |
| Sources | `Mapping_tables_champs_SapHubService_MAJ.xlsx`, `meta2.txt` (métadonnées VOpt 2A), interfaces et `SapHupService.cs` |
| Rapports précédents | `VOpt1_Audit_SapHup_Oracle_vers_SqlServer.md`, `VOpt2_Audit_Mapping_Oracle_vers_SqlServer_DEV.md` |

## Synthèse

- Aucune correspondance n'est **CONFIRMÉE** : aucune source ne valide explicitement le mapping.
- 95 lignes sur 144 sont **CANDIDAT**.
- Les 49 colonnes des deux vues ECO n'ont aucune source SQL Server : elles sont **MANQUANT**.
- Aucune méthode n'est READY.
- La première implémentation est **NO-GO** tant que le mapping n'est pas validé (partie J).

Aucun fichier source n'a été modifié pour cette analyse et aucune base n'a été interrogée. Les colonnes et requêtes de `Mapping_et_requetes_SQL_SapHub.docx` n'ont pas été recroisées ligne par ligne.

## 1. Inventaire

| Source | Volume |
|---|---|
| Mapping Excel | 144 lignes : 95 colonnes SAP (13 tables) et 49 colonnes ECO (2 vues) |
| SQL Server DEV | 17 tables, 114 colonnes, aucune vue, aucune clé primaire ni étrangère |
| Collation | `SQL_Latin1_General_CP850_BIN2` |
| Colonnes SQL Server correspondant à une ligne du mapping | 95 |
| Colonnes SQL Server sans équivalent dans le mapping | 19 : `MATERIAL.MATERIAL_TYPE`, `MATERIAL_TEXT` (3), `ORDER_NUMBER` (3), `PP_PRODUCTION_ORDER_COMPONENT` (2), `RESERVATION` (10) |

Les inventaires sont cohérents : les 95 colonnes SAP du mapping et les 95 colonnes SQL Server correspondantes se répondent une à une.

## A. Matrice des tables

| Objet Oracle | Table SQL Server candidate | Colonnes | Statut |
|---|---|---|---|
| EBAN | DT_SAP_PURCHASE_REQUISITION | 21 / 21 | CANDIDAT |
| EBKN | DT_SAP_PURCHASE_REQUISITION_ACCOUNT | 4 / 4 | CANDIDAT |
| EKKO | DT_SAP_PURCHASING_DATA_HEADER_LEVEL | 5 / 5 | CANDIDAT |
| EKPO | DT_SAP_PURCHASING_DATA_ITEM_LEVEL | 14 / 14 | CANDIDAT |
| EKKN | DT_SAP_PURCHASING_DATA_ACCOUNT_LEVEL | 4 / 4 | CANDIDAT |
| EKBE | DT_SAP_PURCHASE_DOCUMENT_HISTORY | 9 / 9 | CANDIDAT |
| LFA1 | DT_SAP_VENDOR | 5 / 5 | CANDIDAT |
| LFB1 | DT_SAP_VENDOR_TO_COMPANY_CODE | 2 / 2 | CANDIDAT |
| AEOI | DT_SAP_OBJECT_MANAGEMENT_RECORDS_FOR_CHANGE_MASTER | 3 / 3 | CANDIDAT |
| MARA | DT_SAP_MATERIAL | 2 / 2 | CANDIDAT |
| MARC | DT_SAP_MATERIAL_PLANT | 5 / 5 | CANDIDAT |
| MBEW | DT_SAP_MATERIAL_VALUATION | 5 / 5 | CANDIDAT |
| MVER | DT_SAP_MATERIAL_CONSUMPTION | 16 / 16 | CANDIDAT |
| DM_ECO_VIEW_STATUS_DATE | aucune | 0 / 19 | MANQUANT |
| DM_ECO_VIEW_WF_ECO_TASK | aucune | 0 / 30 | MANQUANT |

Pour les 13 tables SAP, les colonnes indexées en SQL Server correspondent aux clés SAP standard (par exemple `PURCHASING_DOCUMENT,ITEM` pour EBELN/EBELP). C'est un indice structurel, mais ce n'est pas une preuve d'unicité : tous les index sont non uniques.

## B. Correspondances confirmées

**Aucune.** Aucune source ne valide explicitement une colonne :
- les colonnes C/D de l'Excel sont vides ;
- il n'y a ni clé primaire ni clé étrangère ;
- les définitions ne sont pas lisibles (`VIEW DEFINITION` = 0).

## C. Correspondances candidates (95 lignes)

Les colonnes SQL Server portent le libellé anglais du dictionnaire SAP de chaque champ. C'est plus qu'une simple ressemblance de noms, mais cela ne suffit pas pour une confirmation.

Le signe ⚠ marque une correspondance à faire valider : ambiguïté de sens ou risque d'inversion (voir parties E et I).

### EBAN → DT_SAP_PURCHASE_REQUISITION

| Oracle | SQL Server | Type SQL Server |
|---|---|---|
| BANFN | PURCHASE_REQUISITION | nvarchar(10) |
| ERNAM | CREATED_BY | nvarchar(12) |
| AFNAM | REQUISITIONER | nvarchar(12) |
| BSART | DOCUMENT_TYPE | nvarchar(4) |
| BNFPO | ITEM_OF_REQUISITION | nvarchar(5) |
| MATNR | MATERIAL | nvarchar(40) |
| FLIEF | FIXED_VENDOR ⚠ | nvarchar(10) |
| LIFNR | DESIRED_VENDOR ⚠ | nvarchar(10) |
| FRGST | RELEASE_STRATEGY | nvarchar(2) |
| STATU | PROCESSING_STATUS ⚠ | nvarchar(1) |
| BANPR | PROCESSING_STATE ⚠ | nvarchar(2) |
| PREIS | VALUATION_PRICE | decimal(18,2) |
| MENGE | QUANTITY_REQUESTED | decimal(18,3) |
| LFDAT | DELIVERY_DATE | datetime |
| KNTTP | ACCOUNT_ASSIGNMENT_CAT | nvarchar(1) |
| BERID | MRP_AREA | nvarchar(10) |
| TXZ01 | SHORT_TEXT | nvarchar(40) |
| ERDAT | CHANGED_ON ⚠ | datetime |
| LOEKZ | DELETION_INDICATOR | nvarchar(1) |
| EBELN | PURCHASE_ORDER_NUMBER | nvarchar(10) |
| RLWRT | TOTAL_VALUE_UPON_RELEASE | decimal(18,2) |

### EBKN → DT_SAP_PURCHASE_REQUISITION_ACCOUNT

| Oracle | SQL Server |
|---|---|
| BANFN | PURCHASE_REQUISITION |
| BNFPO | PURCHASE_REQUISITION_ITEM |
| KOSTL | COST_CENTER |
| AUFNR | ORDER_NUMBER |

### EKKO → DT_SAP_PURCHASING_DATA_HEADER_LEVEL

| Oracle | SQL Server |
|---|---|
| EBELN | PURCHASING_DOCUMENT |
| BSART | PURCHASING_DOCUMENT_TYPE |
| AEDAT | CREATED_ON (datetime) ⚠ |
| ERNAM | CREATED_BY |
| LIFNR | SUPPLIER |

### EKPO → DT_SAP_PURCHASING_DATA_ITEM_LEVEL

| Oracle | SQL Server |
|---|---|
| EBELN | PURCHASING_DOCUMENT |
| EBELP | ITEM |
| MATNR | MATERIAL |
| NETWR | NET_ORDER_VALUE (18,2) |
| MENGE | ORDER_QUANTITY (18,3) |
| WERKS | PLANT |
| KNTTP | ACCOUNT_ASSIGNMENT_CATEGORY |
| TXZ01 | SHORT_TEXT |
| EILDT | START_DATE_FOR_GR_SETTLEMENT |
| NETPR | NET_PRICE (18,2) |
| BANFN | PURCHASE_REQUISITION |
| AFNAM | REQUISITIONER |
| BERID | MRP_AREA |
| AEDAT | CHANGED_ON ⚠ |

### EKKN → DT_SAP_PURCHASING_DATA_ACCOUNT_LEVEL

| Oracle | SQL Server |
|---|---|
| EBELN | PURCHASING_DOCUMENT |
| EBELP | ITEM |
| KOSTL | COST_CENTER |
| AUFNR | ORDER_NUMBER |

### EKBE → DT_SAP_PURCHASE_DOCUMENT_HISTORY

| Oracle | SQL Server |
|---|---|
| EBELN | PURCHASING_DOCUMENT_NUMBER |
| EBELP | ITEM_NUMBER |
| ELIKZ | DELIVERY_COMPLETED |
| VGABE | TRANSACTION_EVENT_TYPE |
| MENGE | QUANTITY |
| DMBTR | AMOUNT_IN_LOCAL_CURRENCY |
| AREWR | GR_IR_CLEARING_VALUE |
| SHKZG | DEBIT_CREDIT_INDICATOR |
| BEWTP | PURCHASE_ORDER_HISTORY_CATEGORY |

### LFA1 → DT_SAP_VENDOR

| Oracle | SQL Server |
|---|---|
| LIFNR | SUPPLIER |
| NAME1 | NAME_1 |
| LAND1 | COUNTRY |
| ORT01 | CITY |
| LOEVM | CENTRAL_DELETION_FLAG |

### LFB1 → DT_SAP_VENDOR_TO_COMPANY_CODE

| Oracle | SQL Server |
|---|---|
| LIFNR | ACCOUNT_NUMBER_OF_SUPPLIER |
| BUKRS | COMPANY_CODE |

### AEOI → DT_SAP_OBJECT_MANAGEMENT_RECORDS_FOR_CHANGE_MASTER

| Oracle | SQL Server |
|---|---|
| OBJKT | OBJECT (nvarchar(120)) |
| REVLV | REVISION_LEVEL |
| AENNR | CHANGE_NUMBER |

### MARA → DT_SAP_MATERIAL

| Oracle | SQL Server |
|---|---|
| MATNR | MATERIAL |
| NTGEW | NET_WEIGHT (18,3) |

### MARC → DT_SAP_MATERIAL_PLANT

| Oracle | SQL Server |
|---|---|
| MATNR | MATERIAL |
| WERKS | PLANT |
| PSTAT | MAINTENANCE_STATUS |
| QMATV | INSPECTION_SETUP |
| BESKZ | PROCUREMENT_TYPE |

### MBEW → DT_SAP_MATERIAL_VALUATION

| Oracle | SQL Server |
|---|---|
| MATNR | MATERIAL_NUMBER |
| BWKEY | VALUATION_AREA |
| KALKL | STANDARD_COST_ESTIMATE_FOR_CURRENT_PERIOD |
| STPRS | STANDARD_PRICE (18,2) |
| PDATL | FISCAL_YEAR_OF_CURRENT_STANDARD_COST_ESTIMATE (nvarchar) |

### MVER → DT_SAP_MATERIAL_CONSUMPTION

| Oracle | SQL Server |
|---|---|
| MATNR | MATERIAL |
| WERKS | PLANT |
| GJAHR | FISCAL_YEAR (nvarchar(4)) |
| PERKZ | PERIOD_INDICATOR |
| GSV01 à GSV12 | TOTAL_CONSUMPTION_01 à 12 (18,3) |

## D. Colonnes manquantes (49)

**DM_ECO_VIEW_STATUS_DATE (19)** : ECO, ECO_DESC, ECO_URGE, ECO_COORD, ECO_COORD_DESC, ECO_CREATION_DATE, ECO_CREATED_BY, ECO_LAST_CHANGE, ECO_LAST_CHANGE_BY, ECO_VALID_FROM, ECO_CATEG, ECO_PROJECT, ECO_SUB_LINE, ECO_TARGET_DATE, ECO_CURRENT_STATUS, ECO_STAT99_DATE, ECO_STAT1_DATE, ECO_STAT2_DATE, ECO_STAT3_DATE.

**DM_ECO_VIEW_WF_ECO_TASK (30)** : ECO, ECO_DESC, ECO_CREATION_DATE, ECO_CREATED_BY, ECO_VALID_FROM, ECO_CURRENT_STATUS, PROD_LINE, ECO_URGE, ECO_COORD, ECO_COORD_DESC, ECO_CATEG, ECO_PROJECT, ECO_SUB_LINE, ECO_TARGET_DATE, ECO_CLOSED_WEEK, WI_PARENT, WI_ID, WI_TEXT, CALCULATED_PLANT, CALCULATED_PLANT_DESC, TYPE_ITEM, WI_ACTUAL_AGENT, WI_STATUS, WI_STATUS_OPEN, WI_STATUS_CLOSED, WI_CREATION_DATE, WI_END_DATE, TMLPSE_WI_CLOSE, WI_FORWARDER, WFD_VERSION.

La base SQL Server ne contient aucune donnée d'en-tête ECO (équivalent AENR), de statut ou de workflow (SWWWIHEAD). La table de changements (AEOI) ne suffit pas à reconstituer ces vues.

## E. Incompatibilités

Aucune incompatibilité de type n'est prouvée. Les types Oracle des 95 colonnes n'ont pas été relevés dans `SapHupDbContext` lors de cette passe. Les points ci-dessous sont des risques potentiels, pas des constats.

| Point | Risque |
|---|---|
| Dates : LFDAT, ERDAT, AEDAT, EILDT | SQL Server les stocke en `datetime`. Si les DTO Oracle les exposent en `string` au format SAP `yyyyMMdd`, il faudra une conversion ; la correspondance sera **INCOMPATIBLE** sans adaptation. |
| GJAHR, PDATL | Stockés en `nvarchar`. Si le code Oracle les traite comme des nombres, la conversion devra être explicite. |
| OBJKT → OBJECT | Longueur de 120 caractères. Une troncature est possible si l'objet Oracle est plus long ; le champ SAP fait 90 caractères, donc a priori pas de problème. |
| Montants et quantités | `decimal(18,2)` et `(18,3)` restent compatibles avec les types SAP CURR/QUAN. À vérifier face au `NUMBER` Oracle et au type des DTO. |
| Codes SAP sur un caractère (LOEKZ, ELIKZ, SHKZG…) | Stockés en `nvarchar` et nullables : la valeur peut être `NULL` ou une chaîne vide, ce qui change les comparaisons `== " "`. |

## F. Couverture par méthode

Les tables par méthode viennent d'un relevé automatique des accès EF dans `SapHupService.cs`. Elles sont à vérifier méthode par méthode avant implémentation.

| Méthode | Tables Oracle | Statut | Motif |
|---|---|---|---|
| GetEcoViewStatusDataAsync (+ Batch) | DM_ECO_VIEW_STATUS_DATE | **BLOCKED** | Source absente |
| GetEcoWfTaskDataAsync (+ Batch) | DM_ECO_VIEW_WF_ECO_TASK | **BLOCKED** | Source absente |
| SearchVendorsAsync | LFA1 | PARTIAL | 1 table, mais collation binaire pour la recherche par nom |
| GetSearchVendorFromNumberAsync | LFA1, LFB1 | PARTIAL | 1 jointure ; LIFNR = SUPPLIER = ACCOUNT_NUMBER_OF_SUPPLIER |
| GetListMaterialMasterRevisionAsync | AEOI | PARTIAL | 1 table ; format de OBJECT à valider |
| GetListMaterialMasterViewsByPlantAsync | MARC | PARTIAL | 1 table |
| GetListMaterialMasterCostVolumeInfoAsync / GetMaterialMasterCostVolumeInfoAsync | MARA, MARC, MBEW, MVER | PARTIAL | 3 jointures ; PERKZ/GJAHR ; MBEW.BWKEY = MARC.WERKS |
| GetUpdateRequestFromPOAsync (+ Batch) | EKPO, EKBE | PARTIAL | Agrégations ; risque de doublons |
| GetAllItemsFromPRAsync (+ Batch) | EBAN, EBKN | PARTIAL | Ambiguïté STATU / BANPR |
| GetAllItemsFromPRByItemAccountAssignmentBatchAsync | EBAN, EBKN | PARTIAL | Idem |
| GetAllItemsFromPOAsync (+ Batch) | EBAN, EBKN, EKKO, EKPO | PARTIAL | 3 jointures et plus |
| GetAllItemsFromPOWithoutPRAsync | EKKO, EKPO, EKKN | PARTIAL | 2 jointures |
| GetPurchaseOrderBetweenDatesAsync | EBAN, EBKN, EKKO, EKKN | PARTIAL | Filtre sur des dates en `datetime` |
| GetSearchPurchaseOrderBetweenDatesAsync | EKKO, EKPO, EKKN | PARTIAL | Idem |
| GetPurchaseOrderFromPOBetweenDatesAsync | EKKO, EKPO, EKKN | PARTIAL | Idem |

**Bilan : 0 READY, 17 PARTIAL et 4 BLOCKED (les méthodes ECO, en version simple et Batch).**

## G. Risques techniques

1. **Pas de clé primaire.** Tous les index sont non uniques. Sans preuve d'unicité, aucune clé ne peut être déclarée ; EF devra utiliser `HasNoKey()` (entités sans clé, en lecture seule).
2. **Doublons.** Une table issue de Snowflake peut contenir plusieurs fois la même ligne logique. Les jointures (EKPO × EKKN × EKBE) et les sommes (EKBE.MENGE / DMBTR) pourraient alors multiplier les résultats.
3. **Collation binaire `CP850_BIN2`.** Les comparaisons tiennent compte de la casse et des accents. Il faut vérifier `SearchVendorsAsync` (recherche par nom) et le comportement de `LIKE`.
4. **Zéros en tête.** Si Snowflake a supprimé les zéros en tête des numéros SAP (MATNR, LIFNR, AUFNR), toutes les égalités échoueront. C'est le risque majeur.
5. **Toutes les colonnes acceptent `NULL`.** Les DTO non nullables sont exposés.
6. **Dates.** Les `datetime` sont-ils en UTC ou en heure locale ? Quelle valeur remplace les dates SAP vides (`00000000`) : `NULL` ou `1900-01-01` ?
7. **Arrondis.** `(18,2)` et `(18,3)` sont alignés sur SAP. Il faut vérifier que les prix et montants ne sont pas limités à 2 décimales alors que le DTO en attend davantage.
8. **Vues ECO absentes.** Aucune reconstruction ne sera faite tant que la source n'est pas connue.

## H. Ordre de migration recommandé (après validation du mapping)

1. **SearchVendorsAsync** et **GetSearchVendorFromNumberAsync** : 1 ou 2 tables, peu de colonnes, clé simple.
2. **GetListMaterialMasterViewsByPlantAsync** (MARC) et **GetListMaterialMasterRevisionAsync** (AEOI) : 1 table chacune.
3. **GetAllItemsFromPRAsync** : 2 tables, une jointure.
4. **GetListMaterialMasterCostVolumeInfoAsync** : 4 tables.
5. **Méthodes achats** (PO, PO entre deux dates, UpdateRequest), en versions simples puis Batch.
6. **Méthodes ECO**, après décision sur leur source.

## I. Questions bloquantes

1. Un dictionnaire de données ou une spécification Snowflake → SQL Server existe-t-il pour transformer ces correspondances candidates en confirmées ?
2. Les numéros SAP (MATNR, LIFNR, AUFNR, EBELN) gardent-ils leurs **zéros en tête** dans SQL Server ?
3. **EBAN.FLIEF / LIFNR** correspondent-ils bien à FIXED_VENDOR / DESIRED_VENDOR ? **STATU / BANPR** correspondent-ils à PROCESSING_STATUS / PROCESSING_STATE, ou l'inverse ?
4. **EBAN.ERDAT → CHANGED_ON**, **EKKO.AEDAT → CREATED_ON** et **EKPO.AEDAT → CHANGED_ON** sont-ils validés ?
5. Les tables sont-elles garanties **sans doublon** sur les colonnes indexées (par exemple EBELN + EBELP) ?
6. Quelle est la **source cible des vues ECO** : une future table SQL Server, le maintien sur Oracle ou une autre API ?
7. Les méthodes non migrables peuvent-elles rester sur Oracle pendant la transition (fonctionnement hybride) ?
8. Comment les dates SAP vides sont-elles représentées : `NULL` ou une date sentinelle ?

## J. Décision

**NO-GO** pour la première implémentation dans l'état actuel : aucune correspondance n'est confirmée, l'unicité n'est pas prouvée et les vues ECO n'ont pas de source.

**GO conditionnel** sur le périmètre **Vendor (LFA1 / LFB1)**, dès que les questions 1, 2 et 5 sont résolues pour ces deux tables. Ce périmètre ne touche que 7 colonnes et 2 tables, sans date ni agrégation ; le seul risque restant est la collation.
