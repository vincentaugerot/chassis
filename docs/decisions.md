# Décisions

Les choix faits en construisant ce dépôt, du plus ancien au plus récent. Une décision remplacée reste ici, marquée par celle qui la remplace.

## 2026-12-11 : les huit paquets .NET et leurs tests (C1)

Source : la démo, à son commit `7e65c836c98b9441b3fad5f3a8220f3492cabb5f` (`origin/main`), dossiers `packages/Chassis.*`, `tests/<App>.Tests/Packages/` et `tests/<App>.IntegrationTests/Packages/`, copiés sans leur historique.

- **Identifiants et espaces de noms.** `PackageId` `VincentAugerot.Chassis.*` (décision du 11 décembre 2026, `Chassis` est pris sur nuget.org), posé une fois dans `src/Directory.Build.props`. Les espaces de noms et les noms d'assembly restent `Chassis.*` : une application passe de la copie en source au paquet sans changer un `using`.
- **Un seul projet de tests**, `tests/Chassis.Tests/`, un dossier par paquet, plus `Repository/` pour le garde-fou. Plus simple qu'un projet par paquet : les tests de `Chassis.Pdf` lisent les images de test de `Chassis.Images`, et la CI lance une seule commande. Espaces de noms des tests : `Chassis.<Paquet>.Tests`.
- **Test S3 en CI.** Les six tests de `Chassis.Files.S3` gardent leur serveur `rclone serve s3` en conteneur (Testcontainers, image épinglée par digest). Les runners Linux de GitHub Actions ont Docker : ils tournent en CI, sans marque. En local, ils demandent Docker.
- **Garde-fou.** Le garde-fou d'extraction de la démo (`ExtractionGuard*`, 6 tests) est remplacé par `tests/Chassis.Tests/Repository/PackageReferences*` (6 tests) : un projet de `src/` ne référence que des paquets NuGet et les autres paquets Chassis (`src/Chassis.X/Chassis.X.csproj`), jamais un autre projet ni une assembly par son chemin.
- **Nombre de tests.** Dans la démo, les mêmes tests sont 194 (188 tests unitaires sous `Packages.Chassis.*` et 6 tests d'intégration pour S3). Ici, 200 : ces 194 plus les 6 du nouveau garde-fou.
- **PDFsharp et MigraDoc épinglés exactement.** `PDFsharp-MigraDoc` et `PDFsharp` à `[6.2.4]`, tous deux référencés par `Chassis.Pdf` : `PDFsharp-MigraDoc` seul demande `PDFsharp` 6.2.4 *ou plus*, et les versions suivantes sont sous AGPL. Le paquet garde `[6.2.4]` dans ses dépendances.
- **Pas d'épinglage transitif central.** `CentralPackageTransitivePinningEnabled` ajoutait chaque paquet épinglé aux dépendances de chaque paquet qui l'atteint (Fluid et Markdig dans `Chassis.Email.Resend`). `System.Security.Cryptography.Pkcs`, que PDFsharp amène en 8.0.1 vulnérable, est donc référencé directement par `Chassis.Pdf` à 10.0.15.
- **Version.** `0.1.0-preview.1` dans `Directory.Build.props`, en attendant la gestion des versions (C3).
- **Pas d'icône de paquet.** Aucun logo n'existe encore ; à ajouter quand il y en aura un (`PackageIcon` dans `Directory.Build.props`).
- **Données de test neutres.** Le nom de l'application, ses adresses et son SIRET sont remplacés dans les tests par des valeurs fictives (« Lefebvre », `lefebvre.test`, SIRET `123 456 789 00012`) ; les renvois des commentaires vers la documentation de la démo sont retirés. Les textes en français des tests restent : les paquets produisent des documents en français.
- **`AGENTS.md` versionné.** Le `.git/info/exclude` local ignore `/AGENTS.md` (fichier d'intégration écrit par l'outil d'agents) : le fichier du dépôt est ajouté avec `git add -f`, comme dans la démo.
