# ADR 0016: o viewer desenha só quando algo muda

- Status: proposta
- Data: 2026-12-27

## Contexto

O viewer usava `@thatopen/components` para cena, câmera e desenho. Ele desenha a cada quadro, mesmo
com o 3D parado, e carrega o web-ifc inteiro na página, embora só o worker de conversão o use. Num
computador sem placa de vídeo, o desenho contínuo ocupava a CPU toda, e um clique no prédio levava
cerca de 400 ms.

## Decisão

1. **Usar só `@thatopen/fragments`,** que guarda, desenha e consulta o modelo. Cena, câmera, luzes e
   ciclo de desenho ficam em `engine/stage.ts`, com Three.js e `camera-controls`, que já eram usados.
2. **Desenhar por meio segundo depois de cada mudança.** Câmera, blocos do modelo, seleção, corte e
   tamanho da tela renovam esse prazo. Enquanto o modelo se atualiza, o desenho não para. A folga existe
   porque os blocos chegam aos poucos do worker.
3. **Manter o crédito à That Open na tela,** com um link no lugar do logotipo que o pacote desenhava.

## Consequências

- O código do viewer caiu de 5,9 MB para 1,2 MB, e o clique no prédio, de 412 ms para 14 ms sem
  placa de vídeo ([medições](../medicoes-etapa-6.md)).
- Quem mudar algo na cena por fora do `Stage` precisa chamar `redraw`. Se esquecer, a mudança só aparece
  quando a câmera se mexer.
- Ferramentas prontas do `@thatopen/components`, como plantas e cotas, teriam de voltar com ele.

## Alternativas descartadas

- **Modo manual do `@thatopen/components`:** resolveria o desenho contínuo, mas não o tamanho.
- **Trocar o web-ifc por um módulo vazio na página:** depende de detalhe interno do pacote e quebraria
  em silêncio numa atualização.
