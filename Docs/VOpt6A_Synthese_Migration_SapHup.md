# VOpt 6A – Synthèse de migration SapHup (Oracle → SQL Server) et protocole de revalidation

- **Nature :** document d'analyse. Aucun code modifié, aucun accès Oracle ni SQL Server pendant sa rédaction.
- **Légende :** **[C]** constaté (mesure ou lecture de code tracée), **[D]** déduit, **[NV]** non vérifié.
- **État des dépôts à la rédaction :**
  - CommonLib `740ad38` (branche Dev), avec les travaux VOpt 5C non commités : 4 fichiers modifiés, 5 fichiers créés ;
  - CreoTools `ce9739e`.

## Sources

| Source | Emplacement | Disponibilité |
|---|---|---|
| VOpt 1, 2, 2B, 2C, 2D, 2E, 3B | `CreoTools\Docs\*.md` | Présents |
| VOpt 3, 3C | Sondes `%TEMP%\SapHupMetaProbe`, `SapHupLoadProbe` et tests DEV | Rapports texte présents, aucun document Markdown |
| VOpt 4A à 4D (AEOI, achats, données 4D) | `%TEMP%\SapHupAeoiProbe\aeoi_rapport.txt`, `SapHupAeoiReplay\aeoi_rejeu_rapport.txt`, `SapHupCostVolProbe\costvol.txt` (section `2_COLONNES_4D`) | Présents. Aucun document Markdown 4x dans `Docs`. |
| VOpt 5A à 5D | `%TEMP%\SapHupCostVolProbe`, `SapHupCostVolOracleProbe\rapport_5B.txt`, `SapHupCostVolReplay\rapport_5D.txt` | Présents |
| Code | `MCG.CommonLib.DataBaseAccess\Services\SapHupSqlService.cs`, `Interfaces\ISapHupSqlService.cs`, `ISapHupService.cs` | Lu |

> Le rapport VOpt « 2 » de la demande correspond à `VOpt2_Audit_Mapping_Oracle_vers_SqlServer_DEV.md`. Le VOpt 2C (Vendor) est aussi intégré.

---

## 1. Suivi des 21 méthodes

Les 21 méthodes sont les 15 méthodes unitaires de `ISapHupService` (chacune en version sync et async) et les 6 méthodes batch (inventaire du VOpt 1).

| # | Méthode (sync / async / batch) | Service Oracle | Service SQL Server | Tables SQL Server | Statut | Validé sur données | Validé face à Oracle | Blocage |
|---|---|---|---|---|---|---|---|---|
| 1 | GetListMaterialMasterViewsByPlant (sync, async) | SapHupService | **Créé** (VOpt 3) | DT_SAP_MATERIAL_PLANT | PARTIAL | [C] Oui, DEV (tests d'intégration) | [C] **Non** : 9,0 % de couples manquants, 171 « X » devenus NULL (VOpt 3B) | Données DEV (QMATV, périmètre usines 2191, 2079, 2099) |
| 2 | GetListMaterialMasterRevision (sync, async) | SapHupService | **Créé** (VOpt 4) | DT_SAP_OBJECT_MANAGEMENT_RECORDS_FOR_CHANGE_MASTER | PARTIAL | [C] Oui, DEV (rejeu 49 objets, sync = async) | [C] Partiel : cas d résolus 43/43, mais 2 triplets et 5 objets toujours absents de DEV | Données DEV incomplètes |
| 3 | GetListMaterialMasterCostVolumeInfo (sync, async) | SapHupService | **Créé** (VOpt 5C, non commité) | DT_SAP_MATERIAL_PLANT, DT_SAP_MATERIAL, DT_SAP_MATERIAL_VALUATION, DT_SAP_MATERIAL_CONSUMPTION | PARTIAL | [C] Oui, DEV : 0 écart face au SQL indépendant | [C] Logique Yconsum identique sur 129/129 couples comparables ; 48/177 couples en écart, imputés aux données (5D) | Resynchronisation DEV, arrondi non vérifié |
| 4 | GetMaterialMasterCostVolumeInfo (sync, async) | SapHupService | **Créé** (5C), délègue au n° 3 | idem n° 3 | PARTIAL | [C] Oui, numéro inconnu → null | [NV] | Comme n° 3 |
| 5 | GetAllItemsFromPO (sync, async) | SapHupService | Non créé | DT_SAP_PURCHASING_DATA_HEADER_LEVEL / ITEM_LEVEL, DT_SAP_PURCHASE_REQUISITION | PARTIAL | [C] Tables chargées (5 004 781 postes) | Non | Code non porté ; correspondance DA ↔ commande à confirmer |
| 6 | GetAllItemsFromPOWithoutPR (sync, async) | SapHupService | Non créé | idem n° 5 | PARTIAL | [C] Tables chargées | Non | Code non porté |
| 7 | GetAllItemsFromPR (sync, async) | SapHupService | Non créé | DT_SAP_PURCHASE_REQUISITION, DT_SAP_PURCHASE_REQUISITION_ACCOUNT | PARTIAL | [C] Chargées, mais 98 % de non-correspondances EBAN/EBKN (2E) | Non | Correspondances EBAN/EBKN ; KOSTL/FLIEF NULL au lieu d'espace |
| 8 | GetPurchaseOrderBetweenDates (sync, async) | SapHupService | Non créé | EBAN, EBKN, EKKN | BLOCKED | [C] EKKN : 114 lignes seulement | Non | EKKN quasi vide |
| 9 | GetSearchPurchaseOrderBetweenDates (sync, async) | SapHupService | Non créé | EKKO, EKPO, EKKN | BLOCKED | [C] EKKN : 114 lignes | Non | EKKN quasi vide |
| 10 | GetPurchaseOrderFromPOBetweenDates (sync, async) | SapHupService | Non créé | EKKO, EKPO, EKKN | BLOCKED | [C] EKKN : 114 lignes | Non | EKKN quasi vide |
| 11 | GetUpdateRequestFromPO (sync, async) | SapHupService | Non créé | DT_SAP_PURCHASE_DOCUMENT_HISTORY (EKBE), EKPO | BLOCKED | [C] EKBE : 0 ligne | Non | Table vide |
| 12 | SearchVendors (sync, async) | SapHupService | Non créé | DT_SAP_VENDOR (LFA1), DT_SAP_VENDOR_TO_COMPANY_CODE (LFB1) | BLOCKED | [C] LFA1 : 0 ligne ; LFB1 : 32 845 | Non | LFA1 vide |
| 13 | GetSearchVendorFromNumber (sync, async) | SapHupService | Non créé | DT_SAP_VENDOR | BLOCKED | [C] LFA1 : 0 ligne | Non | LFA1 vide ; unicité de SUPPLIER inconnue |
| 14 | GetEcoViewStatusData (sync, async) | SapHupService | Non créé | Aucune (DM_ECO_VIEW_STATUS_DATE absente) | BLOCKED | Non | Non | Source absente |
| 15 | GetEcoWfTaskData (sync, async) | SapHupService | Non créé | Aucune (DM_ECO_VIEW_WF_ECO_TASKS absente) | BLOCKED | Non | Non | Source absente |
| 16 | GetEcoViewStatusDataBatch | SapHupService | Non créé | Aucune | BLOCKED | Non | Non | Comme n° 14 |
| 17 | GetEcoWfTaskDataBatch | SapHupService | Non créé | Aucune | BLOCKED | Non | Non | Comme n° 15 |
| 18 | GetAllItemsFromPRBatch | SapHupService | Non créé | comme n° 7 | PARTIAL | [C] Comme n° 7 | Non | Comme n° 7 |
| 19 | GetAllItemsFromPRByItemAccountAssignmentBatch | SapHupService (chemin expérimental, shadow uniquement) | Non créé | comme n° 7, plus EBKN | PARTIAL | [C] Comme n° 7 | Non | Chemin expérimental à confirmer ou abandonner |
| 20 | GetAllItemsFromPOBatch | SapHupService | Non créé | comme n° 5 | PARTIAL | [C] Comme n° 5 | Non | Code non porté |
| 21 | GetUpdateRequestFromPOBatch | SapHupService | Non créé | comme n° 11 | BLOCKED | [C] EKBE vide | Non | Table vide |

**Bilan :**
- Aucune méthode n'est **READY**.
- 4 services SQL Server sont créés : n° 1, 2, 3 et 4, tous **PARTIAL**.
- Côté données : 8 méthodes PARTIAL non portées, 9 BLOCKED.

---

## 2. Écarts connus Oracle / SQL Server (services créés)

| Écart | MARC (ViewsByPlant) | AEOI (Revision) | Coût/volume |
|---|---|---|---|
| Blancs (espace / NULL) | [C] Oracle « espace », SQL NULL pour ISQUALITYVIEW (2 944 lignes, équivalent pour `== "X"`). **171 « X » devenus NULL** : écart réel. | [C] REVISION : Oracle « espace », SQL NULL (19,8 % en DEV). Le service normalise en `" "`. | Sans objet sur les colonnes renvoyées ; BESKZ est transmis brut [D] |
| Doublons MARA | Sans objet | Sans objet | [C] 22 lignes en double dans DT_SAP_MATERIAL (14 matériaux), absentes d'Oracle. Le service garde `Max(NET_WEIGHT)` par MATERIAL ; les 20 lignes dupliquées du 5B ont disparu (5D). |
| PriceKg à poids nul | Sans objet | Sans objet | [C] Comportement Oracle reproduit : `Stprs / (0 + 0,00001)`, soit le prix × 100 000 (7/9 cas E3 côté Oracle). Non corrigé volontairement. |
| Arrondi | Sans objet | Sans objet | [C] Oracle : `Math.Round(double, 2)` (au pair) dans la projection. SQL Server : `decimal` en s'éloignant de zéro (AwayFromZero). [NV] Traduction serveur ou client côté Oracle. [C] Aucun cas à mi-chemin dans l'échantillon 5D. |
| Collation BIN2 | [C] Colonnes `SQL_Latin1_General_CP850_BIN2` : égalité stricte sur la casse et les espaces, identique à Oracle | [C] Idem. Les objets avec espace interne (64 en DEV) sont comparés tels quels. | [C] Idem. FISCAL_YEAR comparé en texte (4 chiffres, vérifié en DEV uniquement). |
| Ordre | [C] Aucun tri dans les deux services : ordre non garanti | [C] Tri ordinal sur REVISION côté SQL ; 1 objet a un ordre (ECO, REV) différent, à égalité de REVISION uniquement | [C] Aucun tri : ordre non garanti des deux côtés (le test 5C compare des ensembles) |
| Doublons MVER | Sans objet | Sans objet | [C] 122 256 groupes à plusieurs lignes, 98 % avec des valeurs différentes (ZAHLR absent). Ils sont additionnés comme dans Oracle ; V1 = V2 = V5 sur 129/129 couples (5D). |
| Périmètre des données | [C] 9 % de couples absents (usines 2191, 2079, 2099) | [C] 2 triplets et 5 objets absents de DEV | [C] 20 couples seulement côté Oracle, 1 seulement côté SQL ; Standard/PDATL différents sur 27 et 47 couples |

---

## 3. Règles de normalisation (par propriété)

Taux mesurés sur SQL Server DEV (sonde `costvol.txt`, section `2_COLONNES_4D`) ; échantillon Oracle : 5 DA, 16 lignes (rapport 5B).

| Propriété | Colonne SQL Server | NULL en DEV | Valeur Oracle observée | Règle | État |
|---|---|---|---|---|---|
| KOSTL | DT_SAP_PURCHASE_REQUISITION_ACCOUNT.COST_CENTER | [C] 294 811 / 547 201 = **53,88 %** ; PURCHASING_DATA_ACCOUNT_LEVEL : 99/114 = 86,84 % | [C] Espace sur 16/16 lignes | NULL → `" "` proposé (représentation Oracle) | **À décider** |
| FLIEF | DT_SAP_PURCHASE_REQUISITION.FIXED_VENDOR | [C] 4 787 / 275 360 = **1,74 %** | [C] Espace 9, valeur 7 | NULL → `" "` proposé | **À décider** |
| LIFNR (DA, souhaité) | DT_SAP_PURCHASE_REQUISITION.DESIRED_VENDOR | [C] 241 818 / 275 360 = **87,82 %** | [C] Espace 16/16 | NULL → `" "` proposé. Garder les zéros sur 10 caractères pour les égalités (2C). | **À décider** |
| AUFNR | …_ACCOUNT.ORDER_NUMBER | [NV] Taux non mesuré (colonne nullable, CP850_BIN2) | [C] Espace 16/16 | NULL → `" "` proposé | **À décider, mesure à faire** |
| BSART | PURCHASING_DOCUMENT_TYPE / DOCUMENT_TYPE | [C] **0 %** (les deux colonnes) | [C] Valeur 16/16 | Aucune normalisation nécessaire | **Décidé [D]** |
| EcoDesc | Aucune (vues ECO absentes) | Sans objet | Non lu | Impossible à définir | **Bloqué** |
| REVISION (AEOI) | REVISION_LEVEL | [C] 19,8 % | Espace | NULL ou blanc → `" "`, tri ordinal | **Décidé et implémenté** |
| ISQUALITYVIEW (MARC) | INSPECTION_SETUP | [C] NULL majoritaire | Espace | Transmis brut (équivalent pour `== "X"`) | **Décidé**, sous réserve de la question Q1 |

---

## 4. Adaptations à prévoir en phase 2 (applications)

| # | Élément | Constat | Adaptation |
|---|---|---|---|
| 1 | `PurchaseOrderFollowUpViewModel.cs:3237` (`GetPurchaseOrderVendorFromNumber`) | [C] Le numéro fournisseur est utilisé sans garde NULL/blanc (cité aux VOpt 4) | Ajouter une garde NULL ou blanc avant la recherche |
| 2 | `PurchaseOrderSapSyncService.cs:772` (`GetPurchaseOrderCostCenterFromNumber`) | [C] `number.TrimStart('0')` lève une exception si `number` est NULL ; KOSTL est NULL à 53,88 % en DEV | Garde NULL, ou normalisation dans le service SQL |
| 3 | `SapCostVolumeInfo.cs:95` | [C] `PDATL.Value.ToString("C")` : une année affichée comme une monnaie (ex. « 2 025,00 € ») | Format d'année (`"0"`) ; à valider côté métier |
| 4 | Type `byte?` de `Mbew.Pdatl` (entité Oracle) | [C] Oracle renvoie 2015–2026, soit 83 valeurs hors plage byte (5B) ; la projection directe vers le DTO `decimal?` contourne le problème | Corriger l'entité en `short?`/`decimal?` si elle est lue hors projection |
| 5 | 16 échecs dans `SapHupServiceTests` | [C] Antérieurs à la migration : « SapHupDbContext doit être résolu via le conteneur DI » | Réécrire les tests via DI ou les marquer comme tests d'intégration Oracle |
| 6 | Choix du fournisseur Oracle / SQL Server | [C] Deux interfaces distinctes (`ISapHupService`, `ISapHupSqlService`), aucune bascule unifiée | Point de sélection (configuration) par domaine de méthodes |
| 7 | Durée de vie DI | [C] `AddSingleton<ISapHupService>` et `AddSingleton<ISapHupSqlService>`. Le service SQL utilise `IDbContextFactory` (compatible Singleton) ; [NV] le service Oracle reçoit-il un contexte scoped ? | Vérifier l'absence de DbContext capturé par un Singleton |
| 8 | Nommage « Oracle* » | [C] `OracleQueryRouter`, `IOracleQueryRouter`, `OracleQueryMode*`, `IOracleShadowRecorder` servent au routage et au shadow quel que soit le fournisseur | Renommer en noms neutres (ex. `SapHupQueryRouter`) en phase 2 |

---

## 5. Questions ouvertes pour l'équipe data

| # | Question | Origine | État |
|---|---|---|---|
| Q1 | Pourquoi des « X » de QMATV deviennent-ils NULL dans INSPECTION_SETUP (171 cas) ? | 3B | Ouverte |
| Q2 | Périmètre d'extraction : usines 2191, 2079 et 2099 partiellement absentes de MARC | 3B, 5B | Ouverte |
| Q3 | DT_SAP_VENDOR (LFA1) vide : chargement prévu ? Unicité de SUPPLIER ? | 2C, 2E | Ouverte |
| Q4 | DT_SAP_PURCHASE_DOCUMENT_HISTORY (EKBE) vide, EKKN à 114 lignes | 2E | Ouverte |
| Q5 | Vues ECO (DM_ECO_VIEW_STATUS_DATE, DM_ECO_VIEW_WF_ECO_TASKS) : source cible ? | 2B, 2D | Ouverte |
| Q6 | 98 % de non-correspondances EBAN ↔ EBKN | 2E | Ouverte |
| Q7 | Colonne ZAHLR absente de MVER : volontaire ? | 5A, 5D | Ouverte. **Impact nul démontré sur l'échantillon** (5D). |
| Q8 | 22 lignes en double dans DT_SAP_MATERIAL | 2E, 5B | Ouverte. Neutralisée par le service. |
| Q9 | Blancs SAP convertis en NULL (KOSTL, FLIEF, LIFNR, AUFNR, REVISION, QMATV) : règle générale de la chaîne Snowflake ? | 4x, 5B | Ouverte |
| Q10 | Fraîcheur et date de l'instantané DEV, et calendrier de resynchronisation | 3B, 5D | Ouverte, **prérequis du protocole § 6** |

---

## 6. Protocole de revalidation face à Oracle (à lancer après resynchronisation de DEV)

### 6.1 Préconditions
- Q10 résolue : date d'instantané DEV connue et alignée sur Oracle (écart ≤ 24 h, à confirmer).
- Sonde hors dépôt dans `%TEMP%\SapHupRevalidation`. Au démarrage, elle s'arrête si la cible SQL Server n'est pas `FRD1-SQL-D1` (ou contient `P1`) ; `ApplicationIntent=ReadOnly`.
- Oracle en lecture seule, uniquement via les méthodes existantes de `SapHupService`, avec un budget d'appels plafonné.
- Aucun numéro dans les rapports ; les détails restent dans des fichiers hors dépôt.

### 6.2 Lots par méthode

| Domaine | Méthode | Lots | Nombre de numéros | Appels Oracle max |
|---|---|---|---|---|
| MARC | GetListMaterialMasterViewsByPlant | Aléatoire SQL (100), plages Oracle (50), formes particulières (50 : zéros en tête, alphanumériques, longueur 18), absents (5), usines 2191/2079/2099 (20) | 225 | 10 (lots de ≤ 50) |
| AEOI | GetListMaterialMasterRevision | Aléatoire (100), REVISION NULL (50), espace interne (20), absents (5), objets/triplets manquants du 4x (7) | 182 | 200 (méthode unitaire) |
| Coût/volume | GetListMaterialMasterCostVolumeInfo | E1 PDATL > 255 (10), E2 doublons MARA (5), E3 poids nul (5), E4 W et M (10), E5 usines 2191/2099 (5), E6 sans MBEW X (5), aléatoire (60) | 100 | 3 (lots de ≤ 45) |

### 6.3 Enregistrement
- La sonde enregistre **toutes les lignes Oracle de chaque lot**, avec toutes les colonnes du DTO, dans `oracle_<domaine>_lignes.tsv`.
- Elle enregistre de même les lignes SQL Server, en sync et en async, dans `sqlserver_<domaine>_lignes.tsv`.
- Elle écrit aussi la liste des numéros par lot et un rapport agrégé `rapport_revalidation.txt`.

### 6.4 Critères d'acceptation (à compléter par le métier)

| Critère | MARC | AEOI | Coût/volume | Décision métier |
|---|---|---|---|---|
| Couples présents d'un seul côté (max %) | ☐ ___ % | ☐ ___ % | ☐ ___ % | ☐ |
| Valeurs différentes hors blancs (max) | ☐ ___ | ☐ ___ | ☐ ___ | ☐ |
| Espace Oracle ↔ NULL SQL accepté ? | ☐ Oui ☐ Non | ☐ (déjà normalisé) | ☐ Sans objet | ☐ |
| Écart d'arrondi de 0,01 accepté (Yconsum, PriceKg) ? | Sans objet | Sans objet | ☐ Oui ☐ Non | ☐ |
| Tolérance Standard / PDATL | Sans objet | Sans objet | ☐ ___ | ☐ |
| Ordre des lignes exigé ? | ☐ | ☐ (tri ordinal) | ☐ | ☐ |
| Sync = async | Obligatoire | Obligatoire | Obligatoire | Acquis |

### 6.5 Vérification de l'arrondi (étude préalable, sans exécution)
1. **Hypothèse à démontrer :** `IQueryable.ToQueryString()` d'EF Core produit le SQL via le générateur du fournisseur (`Oracle.EntityFrameworkCore`) **sans ouvrir de connexion**.
2. **Points à établir par lecture de code et de documentation, sans exécution :**
   - `SapHupDbContext` exige une résolution par DI ([C] message des 16 tests en échec) : un contexte construit avec les seules options Oracle, sans connexion ouverte, suffit-il ?
   - Le fournisseur Oracle exécute-t-il une requête de version serveur (compatibilité SQL) à la construction du modèle ou à la génération du SQL ?
3. **N'exécuter que si les deux points sont démontrés.** Lire alors dans le SQL généré si `ROUND(...)` apparaît (arrondi serveur) ou si la projection est évaluée côté client.
4. **Sinon :** conclure « non vérifiable sans accès » et compléter par un lot ciblé de valeurs à mi-chemin (x,xx5), s'il en existe après resynchronisation.

### 6.6 Sortie attendue
- Une ligne par méthode : statut READY, PARTIAL ou BLOCKED, et critères remplis ou non.
- GO ou NO-GO de bascule, par domaine.

---

## 7. Risques résiduels et décisions en attente

1. **Équivalence Oracle non démontrée** pour les 4 services créés : DEV est décalé (Standard/PDATL différents sur 27/47 couples coût/volume, 9 % de couples MARC absents).
2. **Arrondi :** comportement Oracle (serveur ou client, au pair ou non) non vérifié ; écart possible de 0,01 sur les valeurs à mi-chemin.
3. **QMATV « X » devenus NULL (171 cas) :** impact fonctionnel réel sur la vue Qualité tant que Q1 n'est pas résolue.
4. **Normalisation des blancs** (KOSTL, FLIEF, LIFNR, AUFNR) à décider avant de porter les méthodes achats ; sinon NullReferenceException côté consommateurs (§ 4, points 1 et 2).
5. **Méthodes BLOCKED (9)** dépendantes des données : LFA1, EKBE et EKKN vides ou quasi vides, vues ECO absentes.
6. **FISCAL_YEAR comparé en texte :** sûr pour 4 chiffres (vérifié en DEV), pas vérifié en production.
7. **Doublons MVER et MARA :** absorbés par le service ; un changement de la chaîne Snowflake pourrait modifier les résultats.
8. **Travaux VOpt 5C non commités :** décision de commit et de revue à prendre.
9. **16 tests Oracle en échec :** la non-régression Oracle n'est pas couverte automatiquement.
10. **DI Singleton :** à vérifier pour le service Oracle (§ 4, point 7).
11. **Décisions métier en attente :**
	- format d'affichage de PDATL ;
	- maintien de PriceKg × 100 000 à poids nul ;
	- critères du § 6.4 ;
	- choix entre normaliser les blancs dans les services ou dans les applications.
