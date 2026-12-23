Installation de la BDD – Semaine 2
1. Installation des dépendances

Se placer dans le dossier du projet :

bash
cd GameServerApi


Installer les packages nécessaires :

bash
dotnet add package Microsoft.EntityFrameworkCore.Sqlite
dotnet add package Microsoft.EntityFrameworkCore.Design

2. Installation de dotnet-ef
bash
dotnet tool install --global dotnet-ef


Ajouter dotnet tools au PATH sous Linux :

bash
export PATH="$PATH:$HOME/.dotnet/tools"


Vérifier l'installation :

bash
dotnet ef --version

3. Création de la migration

Créer la migration initiale :

bash
dotnet ef migrations add InitialCreate


Appliquer la migration :

bash
dotnet ef database update


Cette commande crée la base de données SQLite BDD.db et la table Users.

4. Lancer le projet
bash
dotnet restore
dotnet build
dotnet run

5. Commandes utiles
Commande	Description
dotnet restore	Restaurer les dépendances
dotnet build	Compiler le projet
dotnet run	Lancer l'API
dotnet list package	Voir les packages installés
dotnet ef migrations list	Voir les migrations
dotnet ef database update	Appliquer les migrations
6. Vérifier la BDD

Le fichier BDD.db contient la base de données.

La table Users contient :

Id : identifiant automatique.
Username : nom d'utilisateur.
Password : mot de passe haché.
Role : rôle de l'utilisateur.

La base peut être consultée avec une extension SQLite Viewer sur Visual Studio Code.
