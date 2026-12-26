# Contexto: raiz do repositório, porque a imagem leva o IFC de exemplo.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src/api
COPY api/ ./
RUN dotnet publish src/Volumetra.Api -c Release -o /app

# "chiseled": sem shell nem gerenciador de pacotes, e roda sem root. "extra" traz o ICU, que o xBIM exige.
FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled-extra
WORKDIR /app
COPY --from=build /app ./
COPY samples/building-architecture.ifc samples/
ENV Model__Path=samples/building-architecture.ifc
# Commit da imagem: a publicação o consulta para saber quando a versão nova entrou no ar.
ARG REVISION=local
ENV Revision=$REVISION
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Volumetra.Api.dll"]
