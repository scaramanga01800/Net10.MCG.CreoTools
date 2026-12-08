# VOpt 2 — Audit du mapping Oracle vers SQL Server DEV

**Périmètre** : `MCG.CommonLib.DataBaseAccess` — `ISapHupService` / `ISapHupBatchService`
**Mode** : strict read-only. Aucun fichier source modifié, aucune base interrogée.

**Sources consultées (lecture en mémoire uniquement)**
- `Net10.MCG.CommonLib\MCG.CommonLib.DataBaseAccess\Documentation\Mapping_tables_champs_SapHubService_MAJ.xlsx`
- `Net10.MCG.CommonLib\MCG.CommonLib.DataBaseAccess\Documentation\Mapping_et_requetes_SQL_SapHub.docx`
- Code EF existant (`SapHupDbContext.cs`, entités `Models\SapHupDb`, DTO `Models\SapHupDbResult`)

Statuts utilisés : **CONFIRMÉ** · **À VÉRIFIER** · **MANQUANT** · **INCOMPATIBLE**

---

## Synthèse

- Aucun nom SQL Server cible n'est disponible.
- Le fichier de mapping existant ne contient que le côté Oracle (colonnes C et D vides sur les 144 lignes).
- Aucune connexion à SQL Server DEV n'a été effectuée (pas d'autorisation explicite).
- Toutes les lignes de la matrice sont **MANQUANT** côté SQL Server ; toutes les méthodes sont **BLOCKED**.

---

## A. Inventaire du schéma SQL Server DEV disponible

| Élément | Constat | Statut |
|---|---|---|
| Accès SQL Server DEV en lecture seule | Aucune autorisation explicite ; aucune connexion effectuée. | MANQUANT |
| Schémas, tables, vues, colonnes, types, nullabilité, PK/FK, collation | Non consultés. | MANQUANT |

**Prérequis pour avancer (l'un des deux)**
- Autorisation explicite de lecture des **métadonnées** de SQL Server DEV (nom du serveur et de la base, sans identifiants dans le chat).
- Ou export de métadonnées fourni par l'utilisateur : `INFORMATION_SCHEMA.COLUMNS`, `sys.key_constraints`, `sys.foreign_keys`, collation de la base.

---

## B. Matrice Oracle / SQL Server

Le fichier Excel contient une feuille « Mapping » à 4 colonnes : *Table actuelle*, *Champ actuel*, *Nouvelle table*, *Nouveau champ*.

- Colonnes A et B (Oracle) : renseignées sur les 144 lignes.
- Colonnes C et D (SQL Server) : **vides sur les 144 lignes**. **CONFIRMÉ**

Matrice regroupée par objet Oracle. La colonne « Types C# » donne les types des entités EF, pas les types Oracle natifs.

| Objet Oracle | Colonnes | Types C# connus | Objet / colonne SQL Server | Compatibilité | Statut |
|---|---|---|---|---|---|
| DM_ECO_VIEW_STATUS_DATE | 19 (ECO … ECO_STAT3_DATE) | `string`, `DateTime?`, `byte?` | — | inconnue | MANQUANT |
| DM_ECO_VIEW_WF_ECO_TASK(S) | 30 (ECO … WFD_VERSION) | `string`, `long?`, `decimal?`, `DateTime?` | — | inconnue | MANQUANT |
| EBAN | 21 | BNFPO `short`, PREIS/MENGE `decimal?`, dates `DateTime?` | — | inconnue | MANQUANT |
| EBKN | BANFN, BNFPO, KOSTL, AUFNR | BNFPO `short` | — | inconnue | MANQUANT |
| EKKO | EBELN, BSART, AEDAT, ERNAM, LIFNR | AEDAT `DateTime?` | — | inconnue | MANQUANT |
| EKPO | 14 | EBELP `short`, montants `decimal?` | — | inconnue | MANQUANT |
| EKKN | EBELN, EBELP, KOSTL, AUFNR | EBELP `short` | — | inconnue | MANQUANT |
| EKBE | 9 | montants `decimal?` | — | inconnue | MANQUANT |
| LFA1 | LIFNR, NAME1, LAND1, ORT01, LOEVM | `string` | — | inconnue | MANQUANT |
| LFB1 | LIFNR, BUKRS | `string` | — | inconnue | MANQUANT |
| AEOI | OBJKT, REVLV, AENNR | `string` | — | inconnue | MANQUANT |
| MARC | MATNR, WERKS, PSTAT, QMATV, BESKZ | `string` | — | inconnue | MANQUANT |
| MVER | MATNR, WERKS, GJAHR, PERKZ, GSV01 à GSV12 | GJAHR **`byte`**, GSV `decimal?` | — | inconnue | MANQUANT |
| MBEW | MATNR, BWKEY, KALKL, STPRS, PDATL | STPRS `decimal?`, PDATL **`byte?`** | — | inconnue | MANQUANT |
| MARA | MATNR, NTGEW | NTGEW `decimal?` | — | inconnue | MANQUANT |

**Origine des correspondances**
- Fournies par l'utilisateur : **0**
- Vérifiées dans SQL Server DEV : **0**

---

## C. Correspondances confirmées

Aucune. Aucune correspondance n'a été déduite de la ressemblance des noms.

Côté Oracle, l'inventaire est cohérent (**CONFIRMÉ**) :
- Les 144 lignes de l'Excel correspondent aux colonnes identifiées dans le code au VOpt 1.
- Le document Word confirme les mêmes 15 objets et les mêmes 144 lignes de mapping.

---

## D. Correspondances manquantes

- **Lignes vides** : les 144 lignes du mapping n'ont ni table ni champ SQL Server.
- **Colonnes de clés absentes de l'Excel**
  - EBKN.ZEBKN
  - EKKN.ZEKKN
  - MBEW.BWTAR
  - MVER.ZAHLR
  - EKBE : ZEKKN, GJAHR, BELNR, BUZEI (VGABE est présent)
  - AEOI : MANDT, AETYP
- **Impact** : ces colonnes ne sont pas toutes projetées dans les résultats, mais elles font partie des clés EF actuelles. Elles déterminent l'unicité des lignes et les clés du futur DbContext.

---

## E. Incompatibilités et anomalies

1. **Nom de la vue workflow ECO divergent** (**CONFIRMÉ**)
   - Excel et Word : `DM_ECO_VIEW_WF_ECO_TASK`.
   - Code EF : `ToView("DM_ECO_VIEW_WF_ECO_TASKS", "ECC_REPO")`.
   - Le nom correct est à confirmer.
2. **Types suspects dans les entités** (**À VÉRIFIER**)
   - `Mver.Gjahr` en `byte`, alors que le filtre compare à l'année courante moins 3.
   - `Mbew.Pdatl` en `byte?`, alors que `ListMaterialMasterCostVolumeInfoResult.PDATL` est en `decimal?`.
3. **Vues ECO** (**À VÉRIFIER**) : aucune preuve de leur existence dans SQL Server DEV. Vues métier (préfixe `DM_`) potentiellement non reproduites.

---

## F. État de migration de chaque méthode

| Méthode (sync / async / batch) | Objets nécessaires | État |
|---|---|---|
| `GetEcoViewStatusData` / `GetEcoViewStatusDataBatch` | Vue status ECO | **BLOCKED** |
| `GetEcoWfTaskData` / `GetEcoWfTaskDataBatch` | Vue workflow ECO | **BLOCKED** |
| `GetAllItemsFromPO` / `GetAllItemsFromPOBatch` | EBAN, EBKN, EKKO, EKPO | **BLOCKED** |
| `GetAllItemsFromPOWithoutPR` | EKPO, EKKO, EKKN | **BLOCKED** |
| `GetAllItemsFromPR` / `GetAllItemsFromPRBatch` / `GetAllItemsFromPRByItemAccountAssignmentBatch` | EBAN, EBKN | **BLOCKED** |
| `GetPurchaseOrderBetweenDates` | EBAN, EBKN, EKKO, EKKN | **BLOCKED** |
| `GetSearchPurchaseOrderBetweenDates` / `GetPurchaseOrderFromPOBetweenDates` | EKKO, EKPO, EKKN | **BLOCKED** |
| `SearchVendors` / `GetSearchVendorFromNumber` | LFA1, LFB1 | **BLOCKED** |
| `GetUpdateRequestFromPO` / `GetUpdateRequestFromPOBatch` | EKBE, EKPO | **BLOCKED** |
| `GetListMaterialMasterRevision` | AEOI | **BLOCKED** |
| `GetListMaterialMasterViewsByPlant` | MARC | **BLOCKED** |
| `GetListMaterialMasterCostVolumeInfo` / `GetMaterialMasterCostVolumeInfo` | MARC, MARA, MBEW, MVER | **BLOCKED** |

Aucune méthode READY ni PARTIAL.

---

## Points techniques à valider lors de la vérification

Non vérifiables sans le schéma SQL Server.

- **Clés composites** : EBKN, EKKN, EKPO, EKBE, MBEW, MVER ; MARA sans clé. Clé primaire SQL Server identique ou différente ?
- **Jointures externes**
  - EKPO ⟕ EKKN
  - MARC ⟕ MBEW (filtre `KALKL = 'X'` dans la jointure)
  - MARC ⟕ sous-requête MVER
  - Les colonnes de jointure doivent avoir des types identiques des deux côtés : BNFPO / EBELP en `short`, MATNR / WERKS en chaînes.
- **Numériques** : précision et échelle de PREIS, MENGE, NETWR, NETPR, DMBTR, AREWR, STPRS, NTGEW, GSV01 à GSV12 ; type de GJAHR et PDATL.
- **Dates** : type cible (`date`, `datetime2` ou chaîne SAP `YYYYMMDD`). Conditionne les bornes inclusive / exclusive des trois méthodes « BetweenDates ».
- **Collation et chaînes**
  - Base sensible ou non à la casse.
  - Impacts : `SearchVendors` (`ToUpper().Contains`), égalités sur ECO / BANFN / EBELN, tri `OrderBy(REVISION)`.
  - Conservation des zéros à gauche de MATNR, LIFNR, KOSTL (ex. `AllowedKostl` = `"0008010600"`).
- **NULL** : comparer la nullabilité SQL Server à celle des entités (ex. `Eban.Ebeln` en `string?` utilisé dans une jointure interne).
- **Arrondis** : `ROUND` SQL Server peut différer d'Oracle pour `Yconsum` et `PriceKg` selon les types cibles.
- **Clauses IN** : pas de limite à 1000 éléments côté SQL Server, mais limite d'environ 2100 paramètres par requête. Le lot de 500 reste valable si EF Core 10 paramètre la liste (mode de traduction à vérifier).

---

## G. Questions nécessitant une validation utilisateur

1. Autorisez-vous explicitement la lecture **des seules métadonnées** de SQL Server DEV ? Si oui : serveur et base. Sinon : pouvez-vous fournir un export de métadonnées ?
2. Qui renseigne les colonnes C et D du fichier Excel ? Existe-t-il une version plus récente que `…_MAJ.xlsx` ?
3. Nom réel de la vue workflow ECO : `DM_ECO_VIEW_WF_ECO_TASK` ou `DM_ECO_VIEW_WF_ECO_TASKS` ? Existe-t-elle dans SQL Server ?
4. Les colonnes de clés absentes de l'Excel (ZEBKN, ZEKKN, BWTAR, ZAHLR, EKBE GJAHR/BELNR/BUZEI, AEOI MANDT/AETYP) existent-elles côté SQL Server ?
5. Type réel de MVER.GJAHR et MBEW.PDATL ?
6. Collation de la base SQL Server DEV ?
7. Le schéma DEV est-il représentatif du futur schéma PROD ? (aucune hypothèse faite à ce stade)

---

## H. Recommandations pour le futur DbContext SQL Server (non implémentées)

- Scaffolder **uniquement** à partir du schéma SQL Server DEV vérifié, limité aux objets validés en B.
- Déclarer explicitement les clés composites et `HasNoKey` pour les vues ; ne pas reprendre les noms de contraintes Oracle `SYS_C…`.
- Ne pas reprendre `UseCollation("USING_NLS_COMP")` ni les schémas `ECC_REPO` / `ECC_REPO_RO` sans validation.
- Mapper explicitement les entités SQL Server vers les DTO existants, sans modifier les interfaces.
- Prévoir des tests d'équivalence Oracle vs SQL Server DEV, méthode par méthode, avant tout basculement.

---

## I. GO / NO-GO

**NO-GO pour la première implémentation.**

Toutes les méthodes sont BLOCKED, faute de correspondance SQL Server fournie ou vérifiée.

**Conditions de passage à GO**
- Matrice remplie (colonnes C et D de l'Excel), **ou** accès autorisé aux métadonnées SQL Server DEV.
- Réponses aux questions G3 à G6.

Le VOpt 2 sera alors rejoué pour produire la matrice définitive et reclasser chaque méthode en READY / PARTIAL / BLOCKED.
