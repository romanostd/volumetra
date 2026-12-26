# ADR 0003: hospedagem perto de R$ 0

- Status: aceita; a hospedagem da API foi substituída pelo [ADR 0004](0004-api-no-render.md)
- Data: 2026-12-26

## Contexto

É um portfólio público, com poucas visitas e sem receita. O custo precisa ter teto, e o
site precisa abrir mesmo com a API dormindo.

## Decisão

| Parte | Onde | Limite gratuito conferido |
|---|---|---|
| Site | GitHub Pages | 1 GB de site, 100 GB de tráfego por mês |
| API | Azure Container Apps, 0 a 1 réplica, 0,25 vCPU e 0,5 GB | 180 mil vCPU-s, 360 mil GiB-s e 2 milhões de requisições por mês |
| Banco | Neon | 1 GB e 100 CU-horas por mês; dorme após 5 minutos |
| Imagem | GitHub Container Registry, pacote público | sem o custo de um registro no Azure |

Nesse tamanho, a cota da API dá cerca de 200 horas ativas por mês.

1. As sondas do Azure chamam `/health/live`, que não toca no banco. `/health/ready` testa
   o banco e só é chamado no fim da publicação.
2. A infraestrutura está em `infra/main.bicep`. Não há Log Analytics, que é cobrado por GB.
3. O GitHub entra no Azure por OIDC, sem senha guardada. A publicação espera aprovação
   manual no GitHub.

## Consequências

- A primeira visita depois de um tempo parado espera a API subir. A etapa 2 resolve isso
  servindo os exemplos como arquivo estático.
- Uma réplica ligada o mês inteiro usaria 648 mil vCPU-s, acima da cota: tráfego
  constante gera cobrança. O limite de uma réplica põe um teto, e vale criar um alerta de
  orçamento no Azure.
- Sem Log Analytics, não há histórico de logs. A etapa 6 trata disso com OpenTelemetry.
- Site e API ficam em origens diferentes, o que exige CORS.

## Alternativas descartadas

- **Site e API no mesmo contêiner:** dispensa CORS, mas o site dormiria junto com a API.
- **Azure Container Registry:** tem custo mensal fixo.

## Fontes

[Container Apps](https://azure.microsoft.com/en-us/pricing/details/container-apps/),
[Neon](https://neon.com/docs/introduction/plans),
[GitHub Pages](https://docs.github.com/en/pages/getting-started-with-github-pages/github-pages-limits).
