# Volumetra

Processamento de modelos 3D e motor de custos, com BIM como caso de uso.

Estado: **prova técnica**. Abre um IFC no Angular e, ao clicar num elemento, mostra
os dados e as quantidades lidos pelo .NET. O elo entre os dois é o `GlobalId`.

## Rodar

Requer Node 24, .NET SDK 11 e Chrome ou Chromium.

```sh
dotnet run --project api/src/Volumetra.Api --launch-profile http   # porta 5080
cd web && npm ci && npm start                                      # porta 4200
```

## Testar

```sh
cd api && dotnet test
cd web && npm test
cd web && npx playwright install chromium && npm run e2e
```

O `e2e` sobe a API e o front se não estiverem no ar. Para usar um navegador já
instalado, defina `CHROME_PATH`.

## Documentação

- [ADR 0001: o GlobalId liga o 3D ao backend](docs/adr/0001-globalid-liga-3d-e-backend.md)
- [Medições da etapa 0](docs/medicoes-etapa-0.md)
- [Origem e licença dos modelos](samples/README.md)
