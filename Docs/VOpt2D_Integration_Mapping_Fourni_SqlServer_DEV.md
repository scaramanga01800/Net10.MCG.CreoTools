# VOpt 2D : intégration de « Tables et champs à créer.xlsx »

| Élément | Valeur |
|---|---|
| Mode | Analyse en lecture seule |
| Nouvelle source | `MCG.Tools.CREOToolsFluentInterface\Documentation\Tables et champs à créer.xlsx` (feuille Feuil1, 166 lignes) |
| Colonnes de la source | Current table name / Current field name / New Snowflake tables / New fields |
| Sources comparées | Mapping du VOpt 2B, `meta2.txt` (métadonnées SQL Server DEV du VOpt 2A), résultats du VOpt 2C |
| Base cible | `SAP-From-Snowflake` sur `FRD1-SQL-D1` (DEV) |
| Rapports précédents | VOpt 1, VOpt 2, VOpt 2B, VOpt 2C (dossier `Docs`) |

## Synthèse

- Le nouveau fichier fournit les 95 correspondances SAP des 13 tables du périmètre. Elles sont **toutes identiques** à celles proposées au VOpt 2B.
- Les 95 lignes passent de **CANDIDAT** à **FOURNI (fichier)**, sans aucun écart de correspondance. MARA.MTART s'y ajoute, soit 96 lignes FOURNI.
- Aucune ligne ne devient **CONFIRMÉ**, faute de validation sur données. Seule LFB1 a été contrôlée sur données, au VOpt 2C.
- 85 noms de colonnes sur 96 sont écrits dans le fichier avec une casse différente de `sys.columns`.
- Décision : **NO-GO** pour une implémentation immédiate ; **GO conditionnel** sur un pilote MARC (partie 7).

**Conditions d'exécution :**
- Le fichier Excel a été lu en lecture seule.
- Aucun fichier source n'a été modifié et aucune base n'a été interrogée.

## 1. Inventaire du fichier

| Groupe | Lignes |
|---|---|
| 13 tables SAP du périmètre | **96** (95 du VOpt 2B, plus MARA.MTART) |
| Vues ECO (cible `?`) | 49 |
| Hors périmètre | 21 |
| **Total** | **166** ✅ |

Répartition par table source : AEOI 3, AFPO 2, AUFK 3, DM_ECO_VIEW_STATUS_DATE 19, DM_ECO_VIEW_WF_ECO_TASK 30, EBAN 21, EBKN 4, EKBE 9, EKKN 4, EKKO 5, EKPO 14, LFA1 5, LFB1 2, MAKT 3, MARA 3, MARC 5, MBEW 5, MVER 16, RESB_ABAP 10, ZIS_SERIAL_NBR 3.

- Aucun doublon de clé (table + champ) dans le fichier.
- Les 95 correspondances du VOpt 2B sont toutes présentes dans le fichier.

## 2. Cohérence avec le VOpt 2B et avec `meta2.txt`

| Contrôle | Résultat |
|---|---|
| Correspondances identiques au VOpt 2B (sans tenir compte de la casse) | **95 / 95** |
| Correspondances divergentes | **0** |
| Tables et colonnes présentes dans `meta2.txt` | **96 / 96** |
| Colonnes absentes de SQL Server | **0** |
| Casse du fichier identique à `sys.columns` | 11 / 96 |
| **Casse du fichier différente de `sys.columns`** | **85 / 96** ⚠ |

### Écart de forme : la casse des noms

Le fichier écrit les noms de colonnes en casse mixte (`Purchase_Requisition`, `Supplier`…), alors que `sys.columns` les stocke en majuscules (`PURCHASE_REQUISITION`, `SUPPLIER`…).

- Cet écart porte uniquement sur l'écriture des noms, pas sur la correspondance des champs.
- La collation `SQL_Latin1_General_CP850_BIN2` s'applique aux données. Sur ce serveur, la résolution des noms d'objets dépendrait de la collation de la base, ce qui n'a pas été vérifié.
- **Règle à appliquer :** utiliser la casse exacte de `sys.columns` (en majuscules), jamais celle du fichier.

Lignes du périmètre dont la casse est déjà identique (11) : EBAN.ERNAM, EBAN.BANPR, EBAN.BERID, EBAN.RLWRT, EKBE.AREWR, EKKO.AEDAT, EKKO.ERNAM, EKPO.KNTTP, EKPO.EILDT, EKPO.BERID, EKPO.AEDAT.

### Ambiguïtés du VOpt 2B levées par le fichier

| Ligne | Correspondance FOURNI (fichier) | Remarque |
|---|---|---|
| EBAN.FLIEF / LIFNR | FIXED_VENDOR / DESIRED_VENDOR | Pas d'inversion |
| EBAN.STATU / BANPR | PROCESSING_STATUS / PROCESSING_STATE | Pas d'inversion |
| EKKO.AEDAT | CREATED_ON | Conforme |
| EKPO.AEDAT | CHANGED_ON | Conforme |
| EBAN.ERDAT | **CHANGED_ON** | ⚠ Point d'attention métier |

Dans SAP, EBAN.ERDAT est la date de dernière modification. La correspondance avec CHANGED_ON est donc cohérente, mais l'ancien code Oracle utilise peut-être ce champ comme une date de création. À vérifier dans les filtres de dates.

## 3. Reclassement des 96 lignes du périmètre

| Table Oracle → table SQL Server | Lignes | Statut |
|---|---|---|
| EBAN → DT_SAP_PURCHASE_REQUISITION | 21 | FOURNI (fichier) |
| EBKN → DT_SAP_PURCHASE_REQUISITION_ACCOUNT | 4 | FOURNI (fichier) |
| EKKO → DT_SAP_PURCHASING_DATA_HEADER_LEVEL | 5 | FOURNI (fichier) |
| EKPO → DT_SAP_PURCHASING_DATA_ITEM_LEVEL | 14 | FOURNI (fichier) |
| EKKN → DT_SAP_PURCHASING_DATA_ACCOUNT_LEVEL | 4 | FOURNI (fichier) |
| EKBE → DT_SAP_PURCHASE_DOCUMENT_HISTORY | 9 | FOURNI (fichier) |
| LFA1 → DT_SAP_VENDOR | 5 | FOURNI (fichier), table **vide** (VOpt 2C) |
| LFB1 → DT_SAP_VENDOR_TO_COMPANY_CODE | 2 | FOURNI (fichier) ; format, NULL et unicité validés sur données au VOpt 2C |
| AEOI → DT_SAP_OBJECT_MANAGEMENT_RECORDS_FOR_CHANGE_MASTER | 3 | FOURNI (fichier) |
| MARA → DT_SAP_MATERIAL | 2 (+ MTART) | FOURNI (fichier) |
| MARC → DT_SAP_MATERIAL_PLANT | 5 | FOURNI (fichier) |
| MBEW → DT_SAP_MATERIAL_VALUATION | 5 | FOURNI (fichier) |
| MVER → DT_SAP_MATERIAL_CONSUMPTION | 16 | FOURNI (fichier) |

**Bilan :** 0 CONFIRMÉ, 96 FOURNI (fichier), 0 ÉCART de correspondance, et 85 écarts de casse dans l'écriture des noms.

Le détail colonne par colonne est identique à la partie C du rapport VOpt 2B (`VOpt2B_Consolidation_Mapping_Oracle_vers_SqlServer_DEV.md`), en ajoutant MARA.MTART → DT_SAP_MATERIAL.MATERIAL_TYPE.

## 4. Lignes hors périmètre des services (listées, non analysées)

| Source | Cible | Lignes |
|---|---|---|
| MARA.MTART | DT_SAP_MATERIAL.Material_Type | 1 |
| MAKT (MAKTX, MATNR, SPRAS) | DT_SAP_MATERIAL_TEXT | 3 |
| AUFK (ZZORDID, AUFNR, KDAUF) | DT_SAP_ORDER_NUMBER | 3 |
| AFPO (MATNR, AUFNR) | DT_SAP_PP_PRODUCTION_ORDER_COMPONENT | 2 |
| RESB_ABAP (AUFNR, BAUGR, POSNR, POSTP, MATNR, POTX1, BDMNG, MEINS, AUFST, AUFWG) | DT_SAP_RESERVATION | 10 |
| ZIS_SERIAL_NBR (SERIAL_NBR_SALES_DOC, SALES_DOC_2, SALES_DOC) | V_DT_TLM_SD_SERIAL_NBR_LVL1, colonne cible vide | 3 |

`V_DT_TLM_SD_SERIAL_NBR_LVL1` n'existe pas dans `SAP-From-Snowflake`, qui ne contient aucune vue.

## 5. Vues ECO

DM_ECO_VIEW_STATUS_DATE (19 lignes) et DM_ECO_VIEW_WF_ECO_TASK (30 lignes) ont la cible `?` dans le fichier : **MANQUANT**. Rien n'a été reconstruit.

## 6. Reclassement des méthodes

Une méthode ne peut être READY que si toutes ses dépendances sont **confirmées**. Une correspondance FOURNI (fichier) ne suffit pas : en l'absence de validation sur données, le statut maximal est PARTIAL.

| Méthode | Tables | Mapping | Données | Statut |
|---|---|---|---|---|
| GetEcoViewStatusDataAsync (+ Batch) | Vue ECO | MANQUANT | sans objet | **BLOCKED** |
| GetEcoWfTaskDataAsync (+ Batch) | Vue ECO | MANQUANT | sans objet | **BLOCKED** |
| SearchVendorsAsync / SearchVendors | LFA1, LFB1 | 7/7 FOURNI | LFA1 **vide** | **BLOCKED** |
| GetSearchVendorFromNumberAsync / GetSearchVendorFromNumber | LFA1 | 5/5 FOURNI | LFA1 **vide** | **BLOCKED** |
| GetListMaterialMasterRevisionAsync | AEOI | 3/3 FOURNI | non contrôlé | PARTIAL |
| GetListMaterialMasterViewsByPlantAsync | MARC | 5/5 FOURNI | non contrôlé | PARTIAL |
| GetListMaterialMasterCostVolumeInfoAsync / GetMaterialMasterCostVolumeInfoAsync | MARA, MARC, MBEW, MVER | 28/28 FOURNI | non contrôlé | PARTIAL |
| GetAllItemsFromPRAsync (+ Batch, + ByItemAccountAssignment) | EBAN, EBKN | 25/25 FOURNI | non contrôlé | PARTIAL |
| GetAllItemsFromPOAsync (+ Batch) / GetAllItemsFromPOWithoutPRAsync | EKKO, EKPO, EKKN (+ EBAN, EBKN) | FOURNI | non contrôlé | PARTIAL |
| GetUpdateRequestFromPOAsync (+ Batch) | EKBE, EKPO | 23/23 FOURNI | non contrôlé | PARTIAL |
| Méthodes « PO entre deux dates » (×3) | EKKO, EKPO, EKKN | FOURNI | non contrôlé ; ⚠ ERDAT → CHANGED_ON | PARTIAL |

**Bilan : 0 READY, 15 PARTIAL et 6 BLOCKED** (4 méthodes ECO et 2 méthodes Vendor). Le Vendor passe de PARTIAL à BLOCKED à cause de la table vide constatée au VOpt 2C.

L'attribution des tables à chaque méthode vient du relevé automatique des accès EF du VOpt 2B. Elle reste à vérifier méthode par méthode avant implémentation.

## 7. Choix du pilote

Le périmètre Vendor, retenu au VOpt 2B, **ne peut plus être le pilote** tant que `DT_SAP_VENDOR` est vide.

**Pilote recommandé : `GetListMaterialMasterViewsByPlantAsync` (MARC → DT_SAP_MATERIAL_PLANT)**
- une seule table, sans jointure ;
- 5 colonnes, toutes FOURNI (fichier) ;
- types simples : `nvarchar` uniquement, ni date ni montant ;
- index existant sur (MATERIAL, PLANT), qui correspond à la clé SAP.

**Pilote de repli : `GetListMaterialMasterRevisionAsync` (AEOI)**, avec une seule table et 3 colonnes. Le format de OBJECT reste à vérifier : numéro de matériel complété ou non par des zéros.

**Condition avant GO :** passer le pilote de FOURNI à CONFIRMÉ en appliquant à `DT_SAP_MATERIAL_PLANT` les mêmes contrôles qu'au VOpt 2C : volume non nul, zéros en tête de MATERIAL, NULL, doublons sur (MATERIAL, PLANT) et casse.

## Décision

- **NO-GO** pour une implémentation immédiate : aucune dépendance n'est confirmée sur données.
- **GO conditionnel** sur le pilote MARC, dès qu'une sonde VOpt 2E (lecture seule, limitée à `DT_SAP_MATERIAL_PLANT`) aura validé le volume, l'unicité et le format.
