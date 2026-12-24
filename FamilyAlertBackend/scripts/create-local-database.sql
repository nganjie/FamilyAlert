-- Crée le compte et la base de développement. À lancer avec un compte administrateur de PostgreSQL :
--   psql -U postgres -f FamilyAlertBackend/scripts/create-local-database.sql
-- Le mot de passe est demandé à l'écran : il n'est jamais écrit dans un fichier.
CREATE ROLE familyalert LOGIN CREATEDB; -- CREATEDB : les tests créent des bases temporaires
\password familyalert
CREATE DATABASE familyalert OWNER familyalert;
