#!/usr/bin/env bash
# Lancé une seule fois par l'image PostgreSQL, à la création du volume.
# L'API utilise un compte limité à sa base : ni superutilisateur, ni création de base ou de compte.
set -euo pipefail

psql -v ON_ERROR_STOP=1 -v password="$APP_PASSWORD" --username "$POSTGRES_USER" --dbname postgres <<'SQL'
CREATE ROLE familyalert LOGIN PASSWORD :'password' NOSUPERUSER NOCREATEDB NOCREATEROLE;
CREATE DATABASE familyalert OWNER familyalert ENCODING 'UTF8' TEMPLATE template0;
REVOKE ALL ON DATABASE familyalert FROM PUBLIC;
SQL
