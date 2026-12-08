# VOpt 1 — Audit AS-IS Oracle vers SQL Server

**Périmètre** : `MCG.CommonLib.DataBaseAccess` — `ISapHupService` / `ISapHupBatchService`
**Mode** : lecture seule. Aucun fichier source modifié, aucun accès base de données.

Légende : **CONFIRMÉ** = vérifié dans le code · **À VÉRIFIER** = information incomplète · **RECOMMANDATION** = proposition non implémentée.

---

## A. Synthèse de l'architecture existante

| Élément | Constat | Statut |
|---|---|---|
| Interfaces | `Net10.MCG.CommonLib\MCG.CommonLib.DataBaseAccess\Interfaces\ISapHupService.cs`, `ISapHupBatchService.cs` | CONFIRMÉ |
| Implémentations | `Services\SapHupService.cs` (`sealed`), `Services\SapHupBatchService.cs` (`sealed`) | CONFIRMÉ |
| Classe de base | Aucune. Implémentation directe des interfaces. | CONFIRMÉ |
| Accès aux données | EF Core LINQ via `SapHupDbContext` (partial scaffoldé, ~72 900 lignes). Aucun SQL brut, aucun `FromSqlRaw`. Le SQL Oracle d'origine n'existe qu'en commentaires. | CONFIRMÉ |
| Provider | `Oracle.EntityFrameworkCore` 10.23.26200, `options.UseOracle(...)` dans `MCGCommonLibDataBaseAccessServiceCollectionExtensions.AddMcgDataBaseAccessServices`. `Microsoft.EntityFrameworkCore.SqlServer` 10.0.9 déjà référencé (utilisé pour `CreoToolsDb` et `WebTermDb`). | CONFIRMÉ |
| Connexion | `DatabaseOptions.SapHupDb` (section `Database`) : `ConnectionStringTemplate` + `EncryptedUser` + `EncryptedPassword`. Construction par `DbConnectionStringFactory.Build`, déchiffrement par `EncryptionTool` (section `Encryption`). | CONFIRMÉ |
| Lecture seule | `SapHupDbContext_Security.cs` : les 4 surcharges `SaveChanges*` lèvent une exception ; `OnConfiguring` lève une exception si le contexte est instancié hors DI. | CONFIRMÉ |
| Transactions | Aucune. Lecture uniquement, `AsNoTracking` + `QueryTrackingBehavior.NoTracking`. | CONFIRMÉ |
| Exceptions | Aucune gestion dans les services : propagation à l'appelant. Repli Legacy géré dans `OracleQuery\OracleQueryRouter.cs`. | CONFIRMÉ |
| DI | `ISapHupService` enregistré en `AddSingleton` ; `SapHupDbContext` via `AddDbContext` (scoped). | CONFIRMÉ |
| DI batch | Aucun enregistrement de `ISapHupBatchService` ni de `IOracleQueryRouter` trouvé dans le code hors tests. | À VÉRIFIER |
| Conventions | `HasDefaultSchema("ECC_REPO_RO")`, mapping explicite `ToTable(..., "ECC_REPO")`, `UseCollation("USING_NLS_COMP")`. | CONFIRMÉ |
| Nommage | `Build…Query()` privées retournant `IQueryable` ; paires publiques sync / `…Async` ; DTO `Models\SapHupDbResult\*Result.cs` avec propriétés en MAJUSCULES SAP. | CONFIRMÉ |

**Composants associés**

- `Infrastructure\OracleBatchHelper.cs` : `NormalizeKeys`, `Chunk` (limite 1000 — ORA-01795, lot recommandé 500).
- `OracleQuery\*` : `OracleQueryRouter`, `OracleQueryMode` (Legacy, Batch, HistoricalBatch, Candidate), options, validateur, logger.
- `Shadow\IOracleShadowRecorder.cs`.

---

## B. Inventaire des méthodes

Toutes les méthodes sont **READ**. Aucune méthode WRITE ou MIXED.

### ISapHupService (`SapHupService.cs`)

Chaque ligne existe en version synchrone et en version `Async` (`Task<…>`).

| Méthode | Paramètres | Retour | Méthode interne | Fonction métier |
|---|---|---|---|---|
| `GetEcoViewStatusData` | `string eco = "B-002222"` | `List<DmEcoViewStatusDate>` | `BuildGetEcoViewStatusQuery` | Statut d'un ECO |
| `GetEcoWfTaskData` | `string eco = "B-002222"` | `List<DmEcoViewWfEcoTask>` | `BuildGetEcoWfTaskQuery` | Tâches workflow d'un ECO |
| `GetAllItemsFromPO` | `string ebeln` | `List<AllItemsFromPOResult>` | `BuildGetAllItemsFromPOQuery` | Postes DA liés à une commande |
| `GetAllItemsFromPOWithoutPR` | `string ebeln` | `List<AllItemsFromPOWithoutPRResult>` | `BuildGetAllItemsFromPOWithoutPRQuery` | Postes de commande sans DA |
| `GetAllItemsFromPR` | `string banfn` | `List<AllItemsFromPRResult>` | `BuildGetAllItemsFromPRQuery` | Postes d'une DA |
| `GetPurchaseOrderBetweenDates` | `DateTime startDate, DateTime endDate` | `List<PurchaseOrderBetweenDatesResult>` | `BuildPurchaseOrderBetweenDatesQuery` | DA/commandes sur période, filtre centres de coût |
| `GetSearchPurchaseOrderBetweenDates` | `DateTime startDate, DateTime endDate` | `List<PurchaseOrderBetweenDatesResult>` | `BuildSearchPurchaseOrderBetweenDatesQuery` | Commandes sur période, filtre centres de coût |
| `GetPurchaseOrderFromPOBetweenDates` | `DateTime startDate, DateTime endDate` | `List<PurchaseOrderFromPOBetweenDatesResult>` | `BuildPurchaseOrderFromPOBetweenDatesQuery` | Idem, autre DTO |
| `SearchVendors` | `string searchTerm, bool searchByName` | `List<VendorSearchResult>` | `BuildVendorSearchQuery` + `Take(1000)` | Recherche fournisseurs |
| `GetSearchVendorFromNumber` | `string lifnr` | `VendorSearchResult` (nullable) | `BuildSearchVendorFromNumberQuery` + `FirstOrDefault` | Fournisseur par numéro |
| `GetUpdateRequestFromPO` | `string ebeln` | `List<UpdateRequestFromPOResult>` | `BuildUpdateRequestFromPOQuery` | Historique commande (réceptions/factures) |
| `GetListMaterialMasterRevision` | `string material` | `List<ListMaterialMasterRevisionResult>` | `BuildListMaterialMasterRevisionQuery` | Révisions article |
| `GetListMaterialMasterViewsByPlant` | `List<string> materials` | `List<ListMaterialMasterViewsByPlantResult>` | `BuildListMaterialMasterViewsByPlantQuery` | Vues article par division |
| `GetListMaterialMasterCostVolumeInfo` | `List<string> partNumbers` | `List<ListMaterialMasterCostVolumeInfoResult>` | `BuildListMaterialCostVolumeInfoQuery` | Coût standard, consommation, prix/kg |
| `GetMaterialMasterCostVolumeInfo` | `string partNumbers` | `ListMaterialMasterCostVolumeInfoResult` | `GetListMaterialMasterCostVolumeInfo` + `FirstOrDefault` | Idem pour un article |

Constructeur sans paramètre `new SapHupDbContext()` : lève une exception à l'exécution (`OnConfiguring`) — code mort de fait. **CONFIRMÉ**

### ISapHupBatchService (`SapHupBatchService.cs`)

Signature commune : `(IEnumerable<string?> keys, int batchSize = 500)` ; variante `Async` avec `CancellationToken`.
Retour : `Dictionary<string, List<T>>` (comparaison ordinale), une entrée par clé normalisée.
Helpers internes : `Execute`, `ExecuteAsync`, `CreateResult`, `Distribute`, `OracleBatchHelper`.

| Méthode | Requête interne | Clé de regroupement | Équivalent unitaire |
|---|---|---|---|
| `GetEcoViewStatusDataBatch` | `BuildEcoViewStatusBatchQuery` | `Eco` | `GetEcoViewStatusData` |
| `GetEcoWfTaskDataBatch` | `BuildEcoWfTaskBatchQuery` | `Eco` | `GetEcoWfTaskData` |
| `GetAllItemsFromPRBatch` | `BuildAllItemsFromPRBatchQuery` | `BANFN` | `GetAllItemsFromPR` |
| `GetAllItemsFromPRByItemAccountAssignmentBatch` | `BuildAllItemsFromPRByItemAccountAssignmentBatchQuery` | `BANFN` | Chemin C expérimental (Shadow uniquement) |
| `GetAllItemsFromPOBatch` | `BuildAllItemsFromPOBatchQuery` | `EBELN` | `GetAllItemsFromPO` |
| `GetUpdateRequestFromPOBatch` | `BuildUpdateRequestFromPOBatchQuery` | `EBELN` | `GetUpdateRequestFromPO` |

---

## C. Objets Oracle utilisés (CONFIRMÉ — mappings `SapHupDbContext.cs`)

| Objet | Type | Schéma | Clé EF |
|---|---|---|---|
| EBAN | Table | ECC_REPO | Banfn, Bnfpo |
| EBKN | Table | ECC_REPO | Banfn, Bnfpo, Zebkn |
| EKKO | Table | ECC_REPO | Ebeln |
| EKPO | Table | ECC_REPO | Ebeln, Ebelp |
| EKKN | Table | ECC_REPO | Ebeln, Ebelp, Zekkn |
| EKBE | Table | ECC_REPO | Ebeln, Ebelp, Zekkn, Vgabe, Gjahr, Belnr, Buzei |
| LFA1 | Table | ECC_REPO | Lifnr |
| LFB1 | Table | ECC_REPO | Lifnr, Bukrs |
| AEOI | Table | ECC_REPO | Mandt, Aennr, Aetyp, Objkt |
| MARC | Table | ECC_REPO | Matnr, Werks |
| MARA | Table | ECC_REPO | `HasNoKey` (index unique Matnr) |
| MBEW | Table | ECC_REPO | Matnr, Bwkey, Bwtar |
| MVER | Table | ECC_REPO | Matnr, Werks, Gjahr, Perkz, Zahlr |
| DM_ECO_VIEW_STATUS_DATE | Vue | ECC_REPO | `HasNoKey` |
| DM_ECO_VIEW_WF_ECO_TASKS | Vue | ECC_REPO | `HasNoKey` |

Aucune procédure stockée. **CONFIRMÉ**

---

## D. Colonnes Oracle utilisées, par table (CONFIRMÉ)

- **EBAN** : BANFN, BNFPO (`short`), ERNAM, AFNAM, BSART, MATNR, FLIEF, LIFNR, FRGST, STATU, BANPR, PREIS, MENGE, LFDAT, KNTTP, BERID, TXZ01, ERDAT, LOEKZ, EBELN, RLWRT
- **EBKN** : BANFN, BNFPO, KOSTL, AUFNR
- **EKKO** : EBELN, AEDAT, BSART, ERNAM, LIFNR
- **EKPO** : EBELN, EBELP (`short`), MATNR, NETWR, NETPR, MENGE, WERKS, KNTTP, TXZ01, EILDT, BANFN, AFNAM, BERID, AEDAT
- **EKKN** : EBELN, EBELP, KOSTL, AUFNR
- **EKBE** : EBELN, EBELP, ELIKZ, VGABE, MENGE, DMBTR, AREWR, SHKZG, BEWTP
- **LFA1** : LIFNR, NAME1, LAND1, ORT01, LOEVM
- **LFB1** : LIFNR, BUKRS
- **AEOI** : OBJKT, REVLV, AENNR
- **MARC** : MATNR, WERKS, PSTAT, QMATV, BESKZ
- **MARA** : MATNR, NTGEW
- **MBEW** : MATNR, BWKEY, KALKL, STPRS, PDATL
- **MVER** : MATNR, WERKS, GJAHR, PERKZ, GSV01 à GSV12
- **DM_ECO_VIEW_STATUS_DATE** : toutes les colonnes (19 propriétés, `Eco` … `EcoStat3Date`)
- **DM_ECO_VIEW_WF_ECO_TASKS** : toutes les colonnes (30 propriétés, `Eco` … `WfdVersion`)

### Jointures et filtres principaux

- **PO / PR**
  - EBAN ⋈ EBKN sur (BANFN, BNFPO) pour les commandes.
  - `GetAllItemsFromPR` : jointure **sur BANFN seul** + `Distinct`.
  - EKKO ⋈ EKPO sur (EBELN, EBELP = BNFPO).
- **Commandes sans DA** : EKPO ⟕ EKKN (jointure externe gauche).
- **Recherches par dates** : `KOSTL IN AllowedKostl` (10 centres de coût codés en dur).
- **Coût / volume**
  - `WERKS NOT IN` (29 divisions codées en dur).
  - Jointure externe gauche MBEW avec `KALKL = 'X'`.
  - Jointure externe gauche sur la sous-requête MVER (`PERKZ` W ou M, `GJAHR >= année courante - 3`).

---

## E. Dépendances et modèles C#

**Entrées** : types simples uniquement (`string`, `List<string>`, `IEnumerable<string?>`, `DateTime`, `bool`). **CONFIRMÉ**

**Sorties**
- Entités : `DmEcoViewStatusDate`, `DmEcoViewWfEcoTask` (`Models\SapHupDb`).
- DTO (`Models\SapHupDbResult`) : `AllItemsFromPOResult`, `AllItemsFromPOWithoutPRResult`, `AllItemsFromPRResult`, `PurchaseOrderBetweenDatesResult`, `PurchaseOrderFromPOBetweenDatesResult`, `UpdateRequestFromPOResult`, `VendorSearchResult`, `ListMaterialMasterRevisionResult`, `ListMaterialMasterViewsByPlantResult`, `ListMaterialMasterCostVolumeInfoResult`.

**Conversions et règles NULL** (CONFIRMÉ — `BuildListMaterialCostVolumeInfoQuery`, `BuildGetAllItemsFromPOWithoutPRQuery`)
- `Yconsum = Math.Round((double)(cons.AvgYconsumption ?? 0m), 2)` ; 0 si `cons` est null.
- `PriceKg = Math.Round(Stprs / (Ntgew + 0.00001m), 2)` ; 0 si `mbew` est null.
- `Standard = mbew?.Stprs`, sinon 0.
- `KOSTL` / `AUFNR` à null si aucune ligne EKKN.
- Types C# des tables : `short`, `byte`, `decimal?`, `DateTime?`.

**Consommateurs de `ISapHupService`** (CONFIRMÉ — dépôt `Net10.MCG.CreoTools`)
- `MCG.Tools.EcnDataCheck\ViewModel\EcnDataCheckViewModel.cs`
- `MCG.Tools.EcnEcoFollowUp\Services\EcoSapHup\EcoSapHupSyncService.cs`
- `MCG.Tools.EcnEcoFollowUp\ViewModel\EcnEcoFollowUpViewModel.cs`
- `MCG.Tools.PurchaseOrderFollowUp\Services\PurchaseOrderSapSyncService.cs` (reçoit aussi `IOracleQueryRouter` et `IOracleShadowRecorder`, optionnels)
- `MCG.Tools.PurchaseOrderFollowUp\ViewModel\PurchaseOrderFollowUpViewModel.cs`
- `MCG.Tools.PurchaseOrderFollowUp\View\PurchaseOrderFollowUpTabMainView.xaml.cs` (champ dans la vue)
- Tests (mocks) : `EcnEcoFollowUp.Tests`, `PurchaseOrderFollowUp.Tests`

**Consommateurs de `ISapHupBatchService`** (CONFIRMÉ — internes à CommonLib)
- `OracleQuery\OracleQueryRouter.cs`
- `MCG.CommonLib.DataBaseAccess.Tests\SapHupBatchServiceEquivalenceTests.cs`

**Dépendance croisée** : `OracleQueryRouter` dépend des deux interfaces ; ses types (`OracleShadowApi`, `OracleQueryMode`) sont nommés « Oracle ». **CONFIRMÉ**

---

## F. Particularités Oracle à migrer

1. **Limite IN de 1000 éléments** (`OracleBatchHelper.Chunk`) : spécifique Oracle. SQL Server : limite d'environ 2100 paramètres par requête. **CONFIRMÉ**
2. **Schémas et collation** : `HasDefaultSchema("ECC_REPO_RO")`, `ToTable(..., "ECC_REPO")`, `UseCollation("USING_NLS_COMP")`. **CONFIRMÉ**
3. **Noms de contraintes générés** : `SYS_C00xxxxx`. **CONFIRMÉ**
4. **Casse** (`BuildVendorSearchQuery`) : `ToUpper().Contains(...)` ; `Eco ==` sans normalisation. Résultat dépendant de la collation SQL Server. **CONFIRMÉ**
5. **Bornes de dates**
   - `BuildPurchaseOrderBetweenDatesQuery` et `BuildPurchaseOrderFromPOBetweenDatesQuery` : borne haute inclusive (`<= endDate`).
   - `BuildSearchPurchaseOrderBetweenDatesQuery` : borne exclusive (`< endDate + 1 jour`).
   - À conserver à l'identique. **CONFIRMÉ**
6. **Écarts SQL d'origine / LINQ** (`BuildListMaterialCostVolumeInfoQuery`)
   - Condition `mbew.mandt(+) = marc.mandt` abandonnée.
   - `KALKL = 'X'` appliqué dans la jointure externe au lieu du `WHERE`.
   - `UNION` (dédoublonnage) remplacé par un OU logique.
   - La référence fonctionnelle est le LINQ actuel, pas le SQL commenté. **CONFIRMÉ**
7. **Arrondis** : `Math.Round` traduit côté serveur ; le comportement de `ROUND` peut différer entre Oracle et SQL Server. **À VÉRIFIER**
8. **Ordre des résultats** : `Distinct` sans `ORDER BY` → ordre non garanti, sauf révisions (`OrderBy(REVISION)`, tri chaîne dépendant de la collation). **CONFIRMÉ**

---

## G. Proposition d'architecture SQL Server (RECOMMANDATION — non implémentée)

- **Contexte** : nouveau `SapHupSqlDbContext`, scaffoldé depuis SQL Server uniquement pour les 15 objets listés en C, avec le même verrou lecture seule que `SapHupDbContext_Security`.
- **Configuration** : nouvelle entrée `DatabaseOptions.SapHupSqlDb`, construite avec `DbConnectionStringFactory` et `EncryptionTool` existants.
- **Services** : `SapHupSqlService : ISapHupService` et `SapHupSqlBatchService : ISapHupBatchService`, implémentant les **interfaces existantes sans modification**.
- **Projection** : mapping explicite entités SQL Server → DTO existants (`*Result`, `DmEco*`), sans supposer l'identité des noms de tables et colonnes.
- **Réutilisable tel quel** : DTO `SapHupDbResult`, helpers `CreateResult` / `Distribute`, logique `NormalizeKeys`, `DbConnectionStringFactory`, `EncryptionTool`, pattern `Build…Query`.
- **À réimplémenter**
  - DbContext et entités SQL Server.
  - Helper de lots adapté à la limite de paramètres SQL Server.
  - Gestion collation / casse.
  - Sélection du fournisseur (Oracle / SQL Server) par configuration, sans impact sur les consommateurs.
- **Nommage** : suffixe `Sql`, cohérent avec `SapHupService` / `SapHupBatchService`.
- **Validation** : tests d'équivalence Oracle vs SQL Server sur le modèle de `SapHupBatchServiceEquivalenceTests`.

---

## H. Points bloquants et informations manquantes (À VÉRIFIER)

1. Schéma SQL Server cible inconnu : base, schéma, noms de tables/vues, types de colonnes. Les vues `DM_ECO_VIEW_*` existent-elles côté SQL Server ?
2. Collation SQL Server cible (CI / CS) inconnue.
3. `Mver.Gjahr` typé `byte` et `Mbew.Pdatl` typé `byte?` : la comparaison `Gjahr >= année - 3` n'a de sens que si la colonne contient une vraie année. Vérifier la précision Oracle réelle.
4. `ISapHupService` en Singleton dépendant d'un `SapHupDbContext` scoped (dépendance captive) : reproduire ce choix ou non côté SQL Server ?
5. Aucun enregistrement DI de `ISapHupBatchService` / `OracleQueryRouter` trouvé : où sont-ils composés ?
6. Le chemin C (`GetAllItemsFromPRByItemAccountAssignmentBatch`) doit-il être porté côté SQL Server ?
7. Mode d'alimentation de la source SQL Server (réplique d'ECC_REPO ?) et latence attendue par rapport à Oracle.
8. Faut-il généraliser le nommage `Oracle*` de `OracleQueryRouter` et des modes Shadow ?

---

## I. Découpage proposé des prochains VOpt

| VOpt | Contenu |
|---|---|
| 2 | Inventaire du schéma SQL Server et matrice de correspondance tables/colonnes Oracle → SQL Server (lecture seule) |
| 3 | Scaffold `SapHupSqlDbContext` (15 objets), verrou lecture seule, `DatabaseOptions.SapHupSqlDb` |
| 4 | `SapHupSqlService` : méthodes ECO, PO, PR, fournisseurs |
| 5 | `SapHupSqlService` : article (révisions, vues, coût/volume) |
| 6 | `SapHupSqlBatchService` + helper de lots adapté SQL Server |
| 7 | Sélection du fournisseur par configuration, enregistrement DI, tests d'équivalence Oracle vs SQL Server |

---

## Bilan de l'audit

L'existant est homogène : 15 objets Oracle, accès exclusivement en lecture via EF Core LINQ, sans SQL brut ni procédure stockée. Les DTO et les interfaces sont réutilisables sans modification. Les spécificités Oracle se limitent au provider, aux schémas, à la collation et à la limite des clauses `IN`.

## Risques identifiés

- **Écarts silencieux** : collation/casse, arrondis, bornes de dates, ordre des résultats.
- **Écarts déjà présents** entre SQL d'origine et LINQ sur la requête coût/volume (`MANDT`, `KALKL`, `UNION`).
- **Types douteux** : `Gjahr` en `byte`.
- **Durées de vie DI** : service Singleton dépendant d'un contexte scoped.
- **Correspondance SQL Server inconnue** : noms et types des tables/colonnes cibles.

## Décision

**GO sous condition pour le VOpt 2** (lecture seule).
Aucune implémentation (VOpt 3 et suivants) avant la levée des points H1 à H3.
