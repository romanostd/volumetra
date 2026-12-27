FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src/api
COPY api/ ./
RUN dotnet publish src/Volumetra.Api -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled-extra
WORKDIR /app
COPY --from=build /app ./
ARG REVISION=local
ENV Revision=$REVISION
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Volumetra.Api.dll"]
