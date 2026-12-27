# ADR 0011: código sem comentários e um arquivo por papel

- Status: proposta
- Data: 2026-12-27

## Contexto

Quem abre o repositório deve entender o código pelo próprio código. Os componentes traziam HTML dentro
do `.ts`, e o porquê das decisões estava em comentários, que ninguém testa e que envelhecem calados.

## Decisão

1. **Componente em três arquivos:** `.ts`, `.html` e `.css`.
2. **Nenhum comentário no código.** O que ele diria vai para:
   - um nome: `TERRAIN_THAT_CUTS_THE_FLOOR` em vez de um GlobalId com explicação ao lado;
   - um teste, quando é comportamento: `Whole_is_not_added_to_its_parts`;
   - `[Description]`, quando é contrato da API e precisa chegar ao `openapi.json`;
   - um ADR ou [configuracao.md](../configuracao.md), quando é o porquê de uma escolha.
3. **A máquina cobra.** No site, duas regras do ESLint, uma delas escrita aqui
   (`web/eslint/no-comments.mjs`). Na API, um teste lê os fontes com o Roslyn. Ficam de fora só arquivos
   gerados e avisos de licença.
4. **Um motivo para mudar por classe.** Dividir quando há dois motivos reais, como na importação:

   | Peça | Muda quando muda |
   |---|---|
   | `ImportEndpoints` | o HTTP |
   | `ImportAdmission` | um limite ou a regra de reenvio |
   | `ImportQueue` | a reserva no banco |
   | `ImportWorker` | a forma de processar |

   No site, o `IfcViewer` é a fachada: só a pasta `model-viewer/engine` conhece a That Open Engine.
5. **Sem interface para uma implementação só.** Os testes usam o Postgres de verdade, e o módulo já é
   fechado por `internal`. A interface entra quando houver a segunda implementação.

## Consequências

- Os nomes ficam mais longos.
- Uma restrição de terceiro, como um defeito de biblioteca, fica longe da linha que a contorna. Quem
  apagar a linha descobre pelo teste; sem teste, só lendo a documentação.
- YAML, shell e Bicep também estão sem comentários, mas ali nada cobra: depende da revisão.

## Alternativas descartadas

- **Comentar só o porquê:** era a regra anterior. Funciona, mas depende de julgamento a cada linha.
- **Uma interface por serviço:** dobraria os arquivos sem permitir nada novo.
