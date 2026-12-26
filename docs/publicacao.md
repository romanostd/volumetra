# Publicação

O workflow `Deploy` roda a cada push na `main`: testes, imagem, API e site, nessa ordem.
As duas últimas etapas esperam aprovação no GitHub.

## Preparar uma vez

1. **Neon:** criar o projeto e copiar a conexão no formato .NET (`Host=...;Database=...`).
2. **Azure:** criar um grupo de recursos e uma identidade para o GitHub, com permissão só
   nesse grupo.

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
3. **GitHub, em Settings:**
   - Pages: usar "GitHub Actions" como origem.
   - Environments: criar `production` e `github-pages`, com você como revisor obrigatório
     e só a `main` liberada.
   - No `production`, as variáveis `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`,
     `AZURE_SUBSCRIPTION_ID` e `AZURE_RESOURCE_GROUP`, e o segredo
     `DATABASE_CONNECTION_STRING`.
4. **Pacote da imagem:** depois do primeiro envio, tornar `volumetra-api` público. Ele
   nasce privado, e o Azure não conseguiria baixá-lo. O primeiro envio pode falhar com
   `denied`, porque o pacote ainda não existe; repetir a etapa resolve.
