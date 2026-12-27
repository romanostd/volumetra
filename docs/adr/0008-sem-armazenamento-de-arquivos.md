# ADR 0008: sem serviço de armazenamento de arquivos

- Status: proposta; o prazo de 24 horas foi trocado pelo do [ADR 0017](0017-projetos-guardados.md)
- Data: 2026-12-26

## Contexto

O projeto previa o Cloudflare R2 para os IFCs. O plano gratuito dele
[exige passar pelo checkout de uma assinatura](https://developers.cloudflare.com/r2/get-started/),
e a regra é custo zero. Além disso, o servidor só precisa do arquivo até ler as quantidades.

## Decisão

1. O navegador compacta o IFC em gzip antes de enviar. Os exemplos encolheram cinco vezes.
2. O arquivo compactado fica no Postgres, em tabela própria, e é apagado na mesma transação que
   grava o resultado.
3. O servidor lê o IFC sem a geometria e guarda só elementos e quantidades, por 24 horas.
4. O 3D é convertido no navegador de quem enviou e fica guardado lá (Cache Storage).

## Consequências

- Um fornecedor a menos, e arquivo e pedido são gravados juntos ou não são.
- O modelo de quem envia fica no servidor por segundos ou minutos.
- Abrir o endereço em outro navegador não funciona: o envio é de quem enviou, e o 3D não está lá.
- Sem a geometria, a leitura de um IFC de 44 MB usou 287 MB num contêiner de 512 MB
  ([medições](../medicoes-etapa-3.md)).
- O banco limita o volume. No pior caso são 30 arquivos de 12 MB por dia, abaixo do 1 GB gratuito.
- Com a API dormindo, o que venceu fica inacessível, mas só é apagado quando ela acorda. Um
  workflow a acorda a cada 6 horas.

## Quando rever

Se os modelos precisarem durar ou ser compartilhados, ou se os arquivos passarem de dezenas de MB.
Nesse caso, um armazenamento compatível com S3 e envio direto do navegador.

## Alternativas descartadas

- **Disco da hospedagem:** é apagado a cada reinício, justamente quando a retomada precisa dele.
- **Guardar também o 3D no servidor:** multiplicaria o tráfego do banco, que tem cota de 5 GB por mês.
