# ADR 0013: ferramentas do viewer

- Status: proposta
- Data: 2026-12-27

## Contexto

O viewer precisava de régua, corte, seleção de vários elementos, seleção de similares, esmaecer e
voltar à vista inicial. Tudo tem de valer para vários modelos abertos juntos e funcionar por teclado.

## Decisão

1. **O estado das ferramentas não conhece o 3D.** `ViewerTools` e `ElementSelection` só guardam sinais,
   por isso são testados sem navegador. A That Open Engine continua restrita a `model-viewer/engine` e
   ao `SectionCut`.
2. **A régua é desenhada em SVG sobre o 3D.** Só os pontos são guardados, em metros, e projetados na
   tela a cada movimento da câmera. Não há geometria nova na cena para descartar. Em troca, a linha
   aparece mesmo quando há uma parede na frente.
3. **O encaixe vale até 2% da distância da câmera.** Canto tem prioridade sobre aresta. Sem nenhum dos
   dois por perto, vale o ponto clicado na face.
4. **O corte é um plano por vez, paralelo aos eixos do modelo.** Ele é movido por um controle deslizante,
   que já funciona por teclado, em vez de setas arrastáveis no 3D. A faixa do controle cobre a altura
   inteira e, nos lados, só o entorno da construção, para o terreno não tirar a precisão.
5. **Similar é a mesma classe, tipo e material**, a chave de uma linha do quantitativo, em todos os
   modelos abertos. Assim a seleção bate com o que a tabela soma.
6. **No teclado, uma mira faz o papel do ponteiro** e chama o mesmo código do clique.

## Consequências

- O interior do que foi cortado aparece oco, sem preenchimento.
- Num modelo girado em relação aos eixos, o corte lateral sai inclinado em relação às paredes.
- Somar à seleção pede Ctrl, Cmd ou Shift. No toque, só dá para escolher um por vez ou usar os similares.
- Abrir e fechar o viewer 14 vezes usando as ferramentas manteve o número de nós e de ouvintes, e a
  memória do JavaScript se acomodou em 17 MB.
