-- Base et utilisateur de FamilyAlert dans un conteneur PostgreSQL 16 existant.
-- À lancer une seule fois, en superutilisateur (docs/DEPLOIEMENT.md, étape 3).
-- L'utilisateur ne peut créer ni base ni compte. Les tables sont créées par l'API à son démarrage.

CREATE ROLE familyalert LOGIN PASSWORD :password NOSUPERUSER NOCREATEDB NOCREATEROLE;
CREATE DATABASE familyalert OWNER familyalert ENCODING 'UTF8' TEMPLATE template0;
REVOKE ALL ON DATABASE familyalert FROM PUBLIC;
