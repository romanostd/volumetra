# ADR 0015: OpenTelemetry que só liga quando há destino

- Status: proposta
- Data: 2026-12-27

## Contexto

O envio de um IFC passa por um pedido HTTP, uma fila no banco e uma leitura em segundo plano. Quando
algo demora, o log sozinho não diz em qual parte. A API tem 512 MB e 0,1 CPU, então medir não pode
custar caro, e nenhum serviço pago é aceito.

## Decisão

1. **OpenTelemetry, exportando por OTLP.** O código não conhece o fornecedor. Trocar de painel é mudar
   variável de ambiente.
2. **Sem `OTEL_EXPORTER_OTLP_ENDPOINT`, nada é registrado.** Quem roda o projeto não paga por uma
   coleta que ninguém vê.
3. **A leitura tem um trace próprio, ligado ao do envio.** A importação guarda o `traceparent` do pedido, e a
   leitura aponta para ele com um link. Ela pode começar minutos depois, em outra instância, e não faz
   parte do tempo do pedido.
4. **Métricas próprias só para o que decide algo:** respostas dadas aos envios, espera na fila, tempo de
   leitura do IFC e tempo de leitura da planilha do SINAPI. O resto vem do .NET e do Npgsql.
5. **Nada que identifique a pessoa.** Código do visitante, nome do arquivo e endereço IP não viram atributo.
6. **As sondas de saúde e o acompanhamento ao vivo ficam fora da duração dos pedidos.** O segundo dura o
   quanto a leitura durar e esconderia as respostas lentas de verdade.

## Consequências

- No contêiner de 0,1 CPU, ler uma planilha do tamanho da do SINAPI passou de 212 MB para 223 MB de
  pico, sem diferença de tempo que se destaque do ruído ([medições](../medicoes-etapa-6.md)).
- No ambiente local, `docker compose --profile telemetry up -d` sobe o painel do Aspire.
- Em produção falta escolher o destino. O Grafana Cloud tem plano gratuito, sem cartão, com 14 dias de
  histórico, e exige criar uma conta.

## Alternativas descartadas

- **Application Insights:** cobra por volume e prende o código ao Azure.
- **Só logs:** não ligam o envio à leitura, nem mostram percentis.
