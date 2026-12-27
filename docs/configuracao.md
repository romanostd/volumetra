# Por que a configuração é assim

| Onde | Escolha | Motivo |
|---|---|---|
| `web/angular.json` | `API_URL` vazia | Em desenvolvimento, o proxy do Angular leva `/api` ao .NET. A publicação define o endereço |
| `web/src/app/app.config.ts` | `withXhr()` | O `fetch` não informa o progresso de um envio |
| `web/src/app/model-viewer/convert-ifc.ts` | worker descartável | O web-ifc não devolve a memória nativa; ela some com o worker |
| `web/eslint.config.mjs` | duas regras de teclado desligadas em `model-viewer.html` | Apontar no 3D exige ponteiro. Por teclado, o caminho é a tabela |
| `web/playwright.browser.ts` | WebGL por software | O CI não tem GPU |
| `api/Directory.Build.props` | arquivo de documentação ligado, CS1591 desligado | O aviso de `using` sem uso (IDE0005) exige o arquivo |
| `api/Dockerfile` | imagem `chiseled-extra` | Sem shell e sem root. A variante `extra` traz o ICU: sem ele, o xBIM lê todo número como 0, sem erro |
| `api/smoke-test.sh` | confere uma quantidade conhecida | Pega o caso acima na própria imagem |
| `Program.cs` | números estritos no JSON | O padrão aceita número entre aspas, e o contrato diria "número ou texto" |
| `Program.cs` | conexão lida na subida | Um texto malformado derruba a publicação, e não a primeira consulta |
| `appsettings.json` | `ClientAddress:Header` com `CF-Connecting-IP` | É o cabeçalho que a borda do Render sobrescreve. O Bicep troca pelo do Azure ([ADR 0014](adr/0014-limites-de-uso.md)) |
| `RequestLimits.cs` | corpo de até 64 KB, fora dos envios | O padrão aceita 30 MB em qualquer endpoint |
| `RequestLimits.cs` | 503 quando a fila de envios enche, 429 quando a pessoa insiste | O site tenta de novo sozinho no primeiro caso, e não no segundo |
| `ModelsModule.cs` | um envio conferido por vez | A conferência ocupa memória e a única fração de CPU |
| `IfcElementReader.cs` | geometria ignorada | É mais de 80% do arquivo ([medições](medicoes-etapa-3.md)) |
| `ModelsDbContext.cs` | resultado em `json`, e não `jsonb` | Guarda números e ordem como foram gerados |
| `DatabaseSchema.cs` | tabelas criadas no primeiro uso | A API responde `/health/live` mesmo com o banco fora do ar |
| `compose.yaml` | painel do Aspire sem senha e em perfil próprio | Só atende a própria máquina e só sobe quando pedido |
| `appsettings.json` | `Projects:Retention` de 90 dias e `Imports:StoredBytes` de 300 MB | Projeto sem cadastro precisa de prazo e teto para caber no banco gratuito ([ADR 0017](adr/0017-projetos-guardados.md)) |
| `appsettings.json` | `Npgsql` só a partir de aviso | Ele registra cada consulta, com o texto inteiro |
| `compose.yaml` | senha no arquivo | Só para desenvolvimento; a porta atende apenas a própria máquina |
| `compose.yaml` | volume em `/var/lib/postgresql` | A partir da 18, a imagem guarda os dados numa subpasta com a versão |
| `render.yaml` e `infra/main.bicep` | sondas em `/health/live` | `/health/ready` consulta o banco e não o deixaria dormir |
| `infra/main.bicep` | sem Log Analytics, de zero a uma réplica | O primeiro é cobrado por GB; o segundo é o teto de custo |
| `ci.yml` | procura `WARNING` na saída do build | O `ng build` não tem opção para falhar com aviso |
| `deploy.yml` | espera o commit em `/version` | A versão antiga responde até a nova assumir |
| `deploy.yml` | login no Azure por OIDC | Nenhuma senha da nuvem fica no GitHub |
| `deploy.yml` | uma página por rota e a `404.html` | O Pages não conhece as rotas do Angular |
| `wake-api.yml` | acorda a API a cada 6 horas | Dormindo, ela não apaga o que venceu |
| `dependabot.yml` | sem TypeScript 7 e sem `@types/node` novo | O Angular 22 não aceita o primeiro; o segundo acompanha o `.nvmrc` |
| `samples/build-examples.sh` | não refaz um `.frag` existente | O conversor grava um id novo a cada vez e engordaria o Git |
