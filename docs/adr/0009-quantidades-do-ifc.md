# ADR 0009: qual quantidade do IFC vale

- Status: proposta
- Data: 2026-12-26

## Contexto

O orçamento sai das quantidades gravadas no IFC, e nem todas prestam. Nos exemplos do Revit 2021,
toda parede tem dois `NetVolume`. O primeiro é comprimento × altura × largura, em mm³ e declarado
como m³: é o volume bruto. O segundo desconta as aberturas. Lajes trazem `NetArea` maior que
`GrossArea`, e em escadas de vários andares cada peça traz o volume da escada inteira.

O padrão define cada nome. `NetVolume` da parede é o volume
["after subtracting the openings"](https://github.com/buildingSMART/IFC4.3.x-development/blob/c551de579f226896afe8fa25a9cd241c9b00f541/docs/schemas/shared/IfcSharedBldgElements/QuantitySets/Qto_WallBaseQuantities.md),
e desde o IFC4 um nome não pode se repetir no conjunto.

## Decisão

1. Só valor gravado entra. As outras medidas do elemento servem para recusar um valor, nunca para
   calcular um que falta.
2. O líquido vem antes do bruto. Medidas de nomes diferentes nunca são somadas.
3. Um valor é recusado quando contradiz o que o próprio elemento grava, com 10% de folga:

   | Elemento | Conferência |
   |---|---|
   | Parede | área ≤ comprimento × altura; volume ≤ isso × largura |
   | Laje e chapa | volume ≤ área × espessura; área líquida × espessura = volume |
   | Viga, pilar e montante | volume ≤ seção × comprimento |
   | Porta e janela | área = altura × largura |

4. Se ainda sobram valores diferentes para a mesma medida, nenhum entra.
5. Um conjunto não é somado às partes dele. Volume idêntico em peças de classes diferentes do mesmo
   conjunto é do conjunto, e não entra em nenhuma.
6. O site mostra todos os valores, qual entra no total e por que cada outro foi recusado.
7. A leitura continua em Models, porque o arquivo é lido uma vez só. A regra fica em Takeoff, sem
   banco nem web, e é aplicada a cada pedido. Isso revê o que o ADR 0002 previa.

## Consequências

- A casa caiu de 43 para 17 elementos com quantidade, e o prédio de 926 para 507. O número antigo
  contava valor errado e elemento que só traz altura e largura.
- Portas e janelas do Revit ficam sem área: a gravada não é a do vão. Continuam contadas por unidade.
- Pisos do Revit usam a área bruta, com esse nome na tela.
- Erro que não contradiz nada passa. Os montantes do prédio gravam 50 mm de comprimento, que é a
  espessura da peça.
- Comprimento, peso e medidas de outros tipos só têm unidade e sinal conferidos.

## Alternativas descartadas

- **Ficar com o menor valor:** acerta nesses arquivos por sorte, sem explicar por quê.
- **Dividir por mil quando parecer mm:** é corrigir em silêncio, e daria o volume bruto.
- **Regra só para o Revit 2021:** não protege de outros programas com o mesmo defeito.
- **Calcular pela geometria:** no servidor, o xBIM só a suporta no Windows (ADR 0001).
