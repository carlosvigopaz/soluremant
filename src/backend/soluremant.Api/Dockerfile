FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY soluremant.slnx ./
COPY src/backend/soluremant.Domain/ src/backend/soluremant.Domain/
COPY src/backend/soluremant.Application/ src/backend/soluremant.Application/
COPY src/backend/soluremant.Infrastructure/ src/backend/soluremant.Infrastructure/
COPY src/backend/soluremant.ServiceDefaults/ src/backend/soluremant.ServiceDefaults/
COPY src/backend/soluremant.Api/ src/backend/soluremant.Api/
RUN dotnet restore src/backend/soluremant.Api/soluremant.Api.csproj
RUN dotnet publish src/backend/soluremant.Api/soluremant.Api.csproj -c Release -o /out --no-restore

FROM runtime AS final
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet", "soluremant.Api.dll"]
