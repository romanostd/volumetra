# Publicação

O workflow `Deploy` roda a cada push na `main`: testes, imagem e, em paralelo, API e site.
No fim, `smoke` abre o site publicado, vê um exemplo em 3D, cria um projeto com o arquivo de exemplo e o apaga. Se falhar,
os traces ficam na execução. Para rodar daqui: `cd web && SITE_URL=<endereço do site>/ npm run e2e:live`.

As duas publicações esperam aprovação no GitHub. A variável de repositório `API_HOST`
define onde a API vai (`render` ou `azure`); sem ela, só o site é publicado.

## Preparar uma vez

1. **GitHub, em Settings:**
   - Pages: usar "GitHub Actions" como origem.
   - Environments: criar `production` e `github-pages`, com você como revisor obrigatório
     e só a `main` liberada.
2. **Pacote da imagem:** depois do primeiro envio, tornar `volumetra-api` público. Ele
   nasce privado, e a hospedagem não conseguiria baixá-lo. O primeiro envio pode falhar com
   `denied`, porque o pacote ainda não existe; repetir a etapa resolve.
3. **Neon:** criar o projeto na Virgínia (AWS us-east-1) e copiar a conexão no formato .NET
   (`Host=...;Database=...`).
4. **Render:** criar o serviço por
   [este link](https://render.com/deploy?repo=https://github.com/romanostd/volumetra), que lê
   o `render.yaml`, e colar a conexão em `ConnectionStrings__Database`.
5. **Ligar os dois:** no GitHub, criar as variáveis de repositório `API_HOST=render` e
   `API_URL` (endereço do serviço) e, no environment `production`, o segredo
   `RENDER_DEPLOY_HOOK_URL` (no Render: Settings, Deploy Hook).

## Se for usar o Azure

Criar um grupo de recursos e uma identidade para o GitHub, com permissão só nesse grupo.

```sh
az group create -n volumetra -l brazilsouth
az provider register -n Microsoft.App --wait
az identity create -g volumetra -n github-deploy
az role assignment create --role Contributor \
  --assignee-object-id "$(az identity show -g volumetra -n github-deploy --query principalId -o tsv)" \
  --assignee-principal-type ServicePrincipal \
  --scope "$(az group show -n volumetra --query id -o tsv)"
az identity federated-credential create -g volumetra --identity-name github-deploy \
  -n github-production --audiences api://AzureADTokenExchange \
  --issuer https://token.actions.githubusercontent.com \
  --subject "<sub>"
```

Repositórios criados desde 15/07/2026 usam o
[formato com ids](https://learn.microsoft.com/en-us/entra/workload-id/workload-identities-github-immutable-subjects):
`repo:<dono>@<id do dono>/<repo>@<id do repo>:environment:production`. Se o login
falhar, o erro do Azure mostra o `sub` recebido.

No environment `production`, criar as variáveis `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`,
`AZURE_SUBSCRIPTION_ID` e `AZURE_RESOURCE_GROUP` e o segredo `DATABASE_CONNECTION_STRING`.
Depois, usar `API_HOST=azure`.
