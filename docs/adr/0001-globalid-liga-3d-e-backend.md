# ADR 0001: o GlobalId liga o 3D ao backend

- Status: proposta, aguardando aprovação
- Data: 2026-12-26

## Contexto

O navegador mostra a geometria do IFC e o .NET lê as quantidades. Os dois precisam
falar do mesmo elemento sem depender de id interno de nenhuma biblioteca. A geometria
do xBIM só é suportada no Windows e a API roda em Linux.

## Decisão

1. O `GlobalId` do IFC é a chave entre front e back, comparado com diferença entre
   maiúsculas e minúsculas.
2. O front converte o IFC com `@thatopen/fragments` para desenhar e selecionar. O .NET
   lê identidade e quantidades com `Xbim.IO.MemoryModel`, sem geometria.
3. A API só devolve quantidade gravada no arquivo, com a unidade do arquivo. Sem
   quantidade, a lista vem vazia e a tela diz "sem quantidade".
4. A conversão roda num Web Worker encerrado ao terminar. Na página principal, cada
   conversão deixava cerca de 3,5 MB de memória nativa presos.

## Evidências

Os 13 elementos lidos pelo .NET existem no modelo do front; um teste automatizado
repete a comparação. Em dois IFCs maiores (701 e 3.656 elementos) também não faltou
nenhum. Números completos em [medições](../medicoes-etapa-0.md).

## Consequências

- Conjuntos (telhado, chaminé) não têm geometria própria: o clique seleciona a parte.
  O orçamento terá de decidir se soma a parte ou o conjunto, nunca os dois.
- Converter 30 MB no navegador leva cerca de 15 s. Os exemplos prontos devem ser
  servidos já convertidos.
- O IFC é lido duas vezes, uma em cada lado.
- O xBIM declara suporte até o .NET 10. Funcionou no .NET 11; se falhar, a volta é
  trocar a versão do .NET.
- O GlobalId só vale dentro de um arquivo e depende de o exportador mantê-lo entre
  revisões. A comparação de revisões, depois da v1, precisa validar isso.

## Alternativas descartadas

- **Geometria no backend com xBIM:** exige Windows.
- **Ler as quantidades também no front:** o cálculo de custo ficaria fora do servidor.
- **Usar o id numérico da linha do IFC:** muda a cada exportação.
