# Tp_dotnet_gl3_Riadh_Bouhamed

Dépôt des travaux pratiques **Frameworks de développement — ASP.NET Core MVC (.NET 8)** réalisés progressivement autour d'une application de gestion et location de films (`TP1` → `TP4`).

## Structure du dépôt

| Dossier | Thème | Concepts principaux |
|---|---|---|
| [`TP1/`](TP1/) | Prise en main MVC & Routage | Contrôleurs, vues Razor, modèle `Movie`, routage conventionnel et par attributs |
| [`TP2/`](TP2/) | Entity Framework Core & CRUD | `ApplicationDbContext`, SQL Server LocalDB, migrations, seed data, relation `Movie`–`Genre`, pagination & tri |
| [`TP3/`](TP3/) | Multi-contextes, Services & MongoDB | Séparation `ApplicationDbContext` / `RentalDbContext`, locations (`Rental`), avis clients dans MongoDB (`ReviewService`) |
| [`TP4/`](TP4/) | Architecture en couches, Repository générique & Identity | `IGenericRepository<T>`, `UnitOfWork<TContext>`, requêtes LINQ avancées (`ToQueryString`), ASP.NET Core Identity (`ApplicationUser`, rôles `Admin`/`Customer`), concurrence optimiste (`RowVersion`), sécurité (IDOR) |

---

## Prérequis

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server LocalDB (`(localdb)\mssqllocaldb`)
- MongoDB (pour les avis clients dans `TP3` et `TP4`)
- Outil EF Core : `dotnet tool install --global dotnet-ef`

---

## Lancer chaque TP

### TP1 — MVC & Routage
```powershell
cd TP1
dotnet run
```

### TP2 — EF Core & CRUD
```powershell
cd TP2
dotnet ef database update
dotnet run
```

### TP3 — Multi-contextes & MongoDB
```powershell
cd TP3
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet run
```

### TP4 — Architecture en couches & Identity
```powershell
cd TP4

# Configurer le compte Admin via User Secrets
dotnet user-secrets set "AdminSeed:Email" "admin@cinema.local"
dotnet user-secrets set "AdminSeed:Password" "Admin1234"

# Appliquer les migrations des 3 DbContexts
dotnet ef database update --context CatalogDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext

dotnet run
```

---

## Captures d'écran

### TP3 — Catalogue, Genres & Avis MongoDB

#### Liste des films (tri et pagination)
![TP3 Liste des films](Capture/Capture%20d%27%C3%A9cran%202026-12-20%20144021.png)

#### Fiche film et avis MongoDB
![TP3 Détails du film et avis](Capture/Capture%20d%27%C3%A9cran%202026-12-20%20144031.png)

#### Gestion des genres
![TP3 Liste des genres](Capture/Capture%20d%27%C3%A9cran%202026-12-20%20144038.png)

---

### TP4 — Architecture en couches, LINQ & Identity

#### Catalogue connecté (client authentifié, recherche, disponibilité)
![TP4 Catalogue connecté](Capture/Capture%20d%27%C3%A9cran%202026-12-20%20143529_tp4.png)

#### Mes locations (historique du client connecté)
![TP4 Mes locations](Capture/Capture%20d%27%C3%A9cran%202026-12-20%20143553_tp4.png)

#### Statistiques — Nombre de films par genre (`GroupJoin` / `Count`)
![TP4 Nombre de films par genre](Capture/Capture%20d%27%C3%A9cran%202026-12-20%20143600_tp4.png)

#### Pagination LINQ & comparaison SQL (`ToQueryString()` : `OFFSET/FETCH` vs matérialisation prématurée)
![TP4 Pagination LINQ et SQL généré](Capture/_tp4.png)

---

## Compte rendu détaillé (TP4)

Les réponses aux questions **Q1 → Q11**, l'analyse SQL (`ToQueryString()`), et la section *« Ce qui n'a pas marché et comment je l'ai résolu »* se trouvent dans [`TP4/RAPPORT_TP4.md`](TP4/RAPPORT_TP4.md).
La version PDF du livrable est disponible dans [`TP4/RAPPORT_TP4.pdf`](TP4/RAPPORT_TP4.pdf).
