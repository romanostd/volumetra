# Medições da etapa 2

Feitas em 2026-12-26 num contêiner Linux com 4 núcleos e 16 GB, Chromium sem GPU (WebGL por
software), build de produção. Memória residente do processo da aba, com o modelo fechado e
após coleta de lixo.

| Aberturas | IFC de 10,9 MB, convertido no navegador | Prédio já convertido (3,5 MB) |
|---|---|---|
| 1 | 207 MB | 250 MB |
| 5 | 277 MB | 345 MB |
| 10 | 348 MB | 443 MB |
| 15 | 385 MB | 544 MB |
| 20 | 386 MB | 662 MB |
| 30 | 385 MB | 851 MB |
| 40 | 387 MB | 899 MB |

**IFC de 10,9 MB** (pendência da etapa 0, medida na versão 0.1.0): estabiliza na 15ª
abertura e fica igual até a 40ª. Não há vazamento.

**Prédio:** sobe mais e só desacelera perto da 35ª. Três sinais dizem que é memória já
liberada que o navegador ainda não devolveu ao sistema, e não vazamento:

- nenhum worker continua vivo depois de fechar;
- o heap do JavaScript fica em 15 MB, e os buffers, em 5 MB, em todas as aberturas;
- ao simular falta de memória depois de 15 aberturas, a aba cai de 551 MB para 253 MB,
  abaixo dos 264 MB da primeira.

Falta repetir num computador com GPU.
