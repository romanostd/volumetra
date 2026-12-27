# Volumetra

Processamento de modelos 3D e motor de custos, com BIM como caso de uso.

Estado: **projetos guardados**. Quatro projetos prontos abrem no navegador, e dá para criar os seus e
importar os modelos IFC deles. Ao escolher um
elemento no 3D, aparecem o material, as quantidades que o .NET leu do arquivo e o custo. Ao escolher
uma linha do orçamento, os elementos dela se destacam no 3D. A lista de materiais sai para a
construção inteira ou só para o que está escolhido. O elo entre os dois é o `GlobalId`.

No 3D dá para medir, cortar, esmaecer o resto, selecionar vários elementos ou todos os similares e voltar
à vista inicial, com o mouse ou só com o teclado ([ADR 0013](docs/adr/0013-ferramentas-do-viewer.md)).

Os projetos criados ficam guardados sem cadastro, no navegador de quem criou, por 90 dias desde a última
vez que foram abertos ([ADR 0017](docs/adr/0017-projetos-guardados.md)).

Vários IFCs da mesma obra, como arquitetura e estrutura, abrem juntos num projeto. Dá para escolher
quais aparecem no 3D, e o elemento que está em mais de um arquivo conta uma vez só
([ADR 0012](docs/adr/0012-modelos-federados.md)). O orçamento é um só para o projeto inteiro:
se uma linha sai dele, a composição escolhida aparece com aviso, fora do total.

Os exemplos usam preços inventados. No seu modelo, dá para usar os do SINAPI enviando a planilha
baixada da Caixa; o projeto não redistribui esses preços ([ADR 0010](docs/adr/0010-custos-e-orcamento.md)).

**[Abrir o site](https://romanostd.github.io/volumetra/)**. Os exemplos são arquivos do
próprio site, por isso abrem mesmo com a API dormindo. O envio de arquivo depende dela, que leva
cerca de um minuto para acordar.

## Rodar

Requer Node 24, .NET SDK 11 e Docker.

```sh
cd web && npm ci && npm start                                      # site, porta 4200
docker compose up -d --wait                                        # Postgres, porta 5432
dotnet run --project api/src/Volumetra.Api --launch-profile http   # API, porta 5080
```

Os exemplos funcionam só com o site; o envio de arquivos precisa dos três. A API cria as tabelas
na primeira vez.

`http://localhost:5080/health/ready` responde `Healthy` quando a API alcança o banco.

Para ver traces, métricas e logs, suba o painel e aponte a API para ele. O painel abre em
`http://localhost:18888`.

```sh
docker compose --profile telemetry up -d --wait
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4318 OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf \
  dotnet run --project api/src/Volumetra.Api --launch-profile http
```

## Testar

```sh
cd api && dotnet test                 # o teste do banco sobe um Postgres no Docker
cd web && npm run lint && npm test
cd web && npx playwright install chromium && npm run e2e
```

O `e2e` sobe o site e a API se não estiverem no ar, e precisa do Postgres do `compose.yaml`. Para
usar um navegador já instalado, defina `CHROME_PATH`.

Depois de mudar a leitura do IFC, a regra das quantidades ou o cálculo do orçamento, gere de novo os exemplos. O CI recusa
exemplos desatualizados.

```sh
samples/build-examples.sh          # --check só compara
```

Os tipos que o site usa saem do contrato da API. Depois de mudar um endpoint:

```sh
cd api && UPDATE_CONTRACT=1 dotnet test    # atualiza api/openapi.json
cd web && npm run api:types                # atualiza os tipos
```

A imagem da API tem um teste próprio:

```sh
docker build -f api/Dockerfile -t volumetra-api . && api/smoke-test.sh volumetra-api
```

## Organização

| Pasta | Conteúdo |
|---|---|
| `api/src/Volumetra.Api` | Monta os módulos; erros, CORS e saúde |
| `api/src/Volumetra.Common` | O que todo módulo com banco usa |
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
- [ADR 0007: importação assíncrona com a fila no Postgres](docs/adr/0007-importacao-assincrona.md)
- [ADR 0008: sem serviço de armazenamento de arquivos](docs/adr/0008-sem-armazenamento-de-arquivos.md)
- [ADR 0009: qual quantidade do IFC vale](docs/adr/0009-quantidades-do-ifc.md)
- [ADR 0010: preços enviados pela pessoa e orçamento preso à referência](docs/adr/0010-custos-e-orcamento.md)
- [ADR 0011: código sem comentários e um arquivo por papel](docs/adr/0011-codigo-sem-comentarios.md)
- [ADR 0012: modelos federados](docs/adr/0012-modelos-federados.md)
- [ADR 0013: ferramentas do viewer](docs/adr/0013-ferramentas-do-viewer.md)
- [ADR 0014: limites de uso em duas camadas](docs/adr/0014-limites-de-uso.md)
- [ADR 0015: OpenTelemetry que só liga quando há destino](docs/adr/0015-observabilidade.md)
- [ADR 0016: o viewer desenha só quando algo muda](docs/adr/0016-viewer-desenha-so-quando-muda.md)
- [ADR 0017: projetos guardados, sem cadastro](docs/adr/0017-projetos-guardados.md)
- [Por que a configuração é assim](docs/configuracao.md)
- [Publicação](docs/publicacao.md)
- [Medições da etapa 0](docs/medicoes-etapa-0.md)
- [Medições da etapa 2](docs/medicoes-etapa-2.md)
- [Medições da etapa 3](docs/medicoes-etapa-3.md)
- [Medições da etapa 6](docs/medicoes-etapa-6.md)
- [Origem e licença dos modelos](samples/README.md)
