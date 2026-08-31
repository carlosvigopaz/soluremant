#!/usr/bin/env sh
set -eu

required_vars="
SOLUREMANT_DB_NAME
SOLUREMANT_DB_USERNAME
SOLUREMANT_DB_PASSWORD
KEYCLOAK_DB_NAME
KEYCLOAK_DB_USERNAME
KEYCLOAK_DB_PASSWORD
"

for var_name in $required_vars; do
  eval "var_value=\${$var_name:-}"
  if [ -z "$var_value" ]; then
    echo "Missing required PostgreSQL initialization variable: $var_name" >&2
    exit 1
  fi
done

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres \
  -v soluremant_db="$SOLUREMANT_DB_NAME" \
  -v soluremant_user="$SOLUREMANT_DB_USERNAME" \
  -v soluremant_password="$SOLUREMANT_DB_PASSWORD" \
  -v keycloak_db="$KEYCLOAK_DB_NAME" \
  -v keycloak_user="$KEYCLOAK_DB_USERNAME" \
  -v keycloak_password="$KEYCLOAK_DB_PASSWORD" <<'EOSQL'
CREATE ROLE :"soluremant_user" LOGIN PASSWORD :'soluremant_password';
CREATE DATABASE :"soluremant_db" OWNER :"soluremant_user";

CREATE ROLE :"keycloak_user" LOGIN PASSWORD :'keycloak_password';
CREATE DATABASE :"keycloak_db" OWNER :"keycloak_user";
EOSQL
