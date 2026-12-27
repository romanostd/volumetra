# ADR 0018: tabela do SINAPI publicada uma vez por mês para todos

- Status: proposta; substitui os itens 1 e 2 do [ADR 0010](0010-custos-e-orcamento.md) quanto à origem dos preços
- Data: 2026-12-27

## Contexto

Exigir que cada pessoa baixe e envie a planilha da Caixa afasta quem só quer orçar um modelo. A
tabela muda uma vez por mês e é a mesma para todos.

A planilha não traz licença escrita. A Caixa a publica para atender ao Decreto nº 7.983/2013, e os
termos do site reservam os direitos.

A versão 0.11.0 fazia a API buscar a planilha sozinha. O site da Caixa respondeu 403 ao servidor.

## Decisão

1. **Quem mantém o site publica a planilha do mês** na página `/sinapi`. A API guarda as 81 tabelas
   (27 estados e 3 regimes de encargos), que passam a valer para todo visitante.
2. **Recusa é respeitada.** A busca automática saiu do código, sem intermediário para contornar o bloqueio.
3. **Só um navegador publica.** O site não tem contas: cada navegador já tem um identificador
   aleatório de 122 bits. `Costs:Publisher` guarda o SHA-256 do autorizado, que não permite voltar ao
   identificador. Vazio, ninguém publica.
4. **Os preços servem para calcular.** A tela mostra fonte, estado, mês e data de emissão. Não há
   tabela para baixar, nem cópia no repositório.
5. **Mês publicado não muda.** Os orçamentos feitos com ele continuam dando o mesmo resultado.
6. **O envio individual continua,** para quem precisa de outro mês.
7. **Uma tarefa pesada por vez.** Ler a planilha e ler um IFC disputam os mesmos 512 MB.

## Consequências

- Sobra um passo manual por mês. Sem ele, vale o último mês publicado, com a data na tela.
- Se o navegador autorizado perder os dados, é preciso trocar a configuração.
- O risco de a Caixa pedir a retirada existe. As tabelas são apagadas do banco sem mexer no código.
- Cada mês ocupa cerca de 2,5 MB no banco, comprimido.

## Alternativas descartadas

- **Trocar de servidor ou disfarçar o pedido até passar:** contorna uma recusa.
- **Conta de administrador com senha:** mais uma credencial para guardar, por um envio ao mês.
- **Um serviço pago ou API de terceiros com os preços:** tem custo e muda a fonte.
- **Gravar a planilha no repositório:** seria redistribuir a tabela.
