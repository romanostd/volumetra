# Volumetra

Processamento de modelos 3D e motor de custos, com BIM como caso de uso.

Estado: **viewer e exemplos**. Três modelos abrem no navegador e, ao escolher um elemento
no 3D ou na lista, aparecem as quantidades que o .NET leu do IFC. O elo entre os dois é o
`GlobalId`. O envio de arquivos ainda não existe.

**[Abrir o site](https://romanostd.github.io/volumetra/)**. Os exemplos são arquivos do
próprio site, por isso abrem mesmo com a API dormindo.

## Rodar

Requer Node 24, .NET SDK 11 e Docker.

```sh
cd web && npm ci && npm start                                      # site, porta 4200
docker compose up -d --wait                                        # Postgres, porta 5432
dotnet run --project api/src/Volumetra.Api --launch-profile http   # API, porta 5080
```

O site funciona sozinho; por enquanto, a API só é usada para gerar os exemplos.

`http://localhost:5080/health/ready` responde `Healthy` quando a API alcança o banco.

## Testar

```sh
cd api && dotnet test                 # o teste do banco sobe um Postgres no Docker
cd web && npm run lint && npm test
cd web && npx playwright install chromium && npm run e2e
```

O `e2e` sobe o site se ele não estiver no ar. Para usar um navegador já
instalado, defina `CHROME_PATH`.

Depois de mudar a leitura do IFC, gere de novo as quantidades dos exemplos. O CI recusa
exemplos desatualizados.

```sh
samples/build-examples.sh          # --check só compara
```

A imagem da API tem um teste próprio:

```sh
docker build -f api/Dockerfile -t volumetra-api . && api/smoke-test.sh volumetra-api
```

## Organização

| Pasta | Conteúdo |
|---|---|
| `api/src/Volumetra.Api` | Monta os módulos; erros, CORS e saúde |
| `api/src/Modules` | Models, Takeoff (quantitativos), Costs e Budgets |
| `web` | Site em Angular |
| `render.yaml` | API no Render |
| `infra` | Azure Container Apps em Bicep, hoje desligado |
| `samples` | Modelos de exemplo, com origem e licença |

## Documentação

- [ADR 0001: o GlobalId liga o 3D ao backend](docs/adr/0001-globalid-liga-3d-e-backend.md)
- [ADR 0002: monólito modular](docs/adr/0002-monolito-modular.md)
- [ADR 0003: hospedagem perto de R$ 0](docs/adr/0003-hospedagem-perto-de-zero.md)
- [ADR 0004: API no Render e exemplo como arquivo](docs/adr/0004-api-no-render.md)
- [ADR 0005: exemplos como arquivos versionados](docs/adr/0005-exemplos-como-arquivos.md)
- [ADR 0006: idioma trocado em execução](docs/adr/0006-idioma-em-execucao.md)
- [Publicação](docs/publicacao.md)
- [Medições da etapa 0](docs/medicoes-etapa-0.md)
- [Medições da etapa 2](docs/medicoes-etapa-2.md)
- [Origem e licença dos modelos](samples/README.md)
