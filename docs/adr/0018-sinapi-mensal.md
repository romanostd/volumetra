# ADR 0018: tabela do SINAPI buscada todo mês pela API

- Status: proposta; substitui os itens 1 e 2 do [ADR 0010](0010-custos-e-orcamento.md) quanto à origem dos preços
- Data: 2026-12-27

## Contexto

Exigir que cada pessoa baixe e envie a planilha da Caixa afasta quem só quer orçar um modelo. A
tabela muda uma vez por mês e é a mesma para todos.

A planilha não traz licença escrita. A Caixa a publica para atender ao Decreto nº 7.983/2013, e os
termos do site reservam os direitos.

## Decisão

1. **A API busca a planilha do mês e guarda as 81 tabelas** (27 estados e 3 regimes de encargos).
   Se já tem a mais recente, não faz pedido nenhum à Caixa.
2. **Os preços servem para calcular.** A tela mostra fonte, estado, mês e data de emissão. Não há
   tabela para baixar, nem cópia no repositório.
3. **Recusa é respeitada.** O cliente se identifica, faz no máximo uma busca a cada 6 horas, contando
   os reinícios, e não usa intermediário para contornar bloqueio.
4. **Mês que falha não apaga o anterior.** O orçamento continua com o mês que mostra na tela.
5. **O envio da planilha continua,** para outro mês ou para quando a busca não funcionar.
6. **Uma tarefa pesada por vez.** Ler a planilha e ler um IFC disputam os mesmos 512 MB.

## Consequências

- O risco de a Caixa pedir a retirada existe. Esvaziar `Costs:SinapiUrl` desliga a busca.
- Cada mês ocupa cerca de 2,5 MB no banco, comprimido, e os antigos ficam para os orçamentos que os usam.
- Se as colunas mudarem, o mês é recusado e o anterior continua.

## Alternativas descartadas

- **Um serviço pago ou API de terceiros com os preços:** tem custo e muda a fonte.
- **Gravar a planilha no repositório:** seria redistribuir a tabela.
