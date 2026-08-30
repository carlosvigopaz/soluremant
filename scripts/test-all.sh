#!/usr/bin/env sh
set -eu
dotnet restore soluremant.slnx
dotnet build soluremant.slnx --configuration Release
dotnet test soluremant.slnx --configuration Release --no-build
npm ci --prefix src/frontend/soluremant-web
npm run lint --prefix src/frontend/soluremant-web
npm run test --prefix src/frontend/soluremant-web
npm run build --prefix src/frontend/soluremant-web
docker compose config
