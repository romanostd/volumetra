# Medições da etapa 6

Feitas em 2026-12-27 num contêiner Linux com 4 núcleos, sem placa de vídeo.

## Viewer

Build de produção, Chromium com WebGL por software. "Antes" é a versão 0.8.0.

| | Antes | Depois |
|---|---|---|
| Código do viewer, sem compactar | 5,9 MB | 1,2 MB |
| Casa pronta, com CPU 4 vezes mais lenta | 3,7 s | 2,9 s |
| Prédio pronto, com CPU 4 vezes mais lenta | 3,9 s | 3,4 s |
| Do clique no prédio aos dados na tela (mediana de 12) | 412 ms | 14 ms |
| Uso da linha principal com o 3D parado | 100% | 1% |
| Heap depois de abrir e fechar a casa 12 vezes | 16,7 MB | 9,1 MB |

O ganho no clique é de quem não tem placa de vídeo: antes, o clique disputava a CPU com o desenho
contínuo. Com placa de vídeo, a diferença esperada é menor e não foi medida. Os workers terminam ao
fechar, e o número de nós e de ouvintes da página não cresce.

## Planilha do SINAPI

A planilha usada é inventada, com as dimensões da oficial de 11/2026: 10.767 linhas por aba de custo,
58 colunas, 68 mil linhas no Analítico, 14 MB dentro de um zip de 18 MB. As dimensões vieram do
arquivo da Caixa. API na imagem de produção com 0,1 CPU e 512 MB, como na hospedagem.

| | Tempo | Pico de memória |
|---|---|---|
| Planilha com as dimensões da oficial | 50 s | 230 MB |
| Planilha menor (12 MB), sem telemetria | 50 s | 212 MB |
| Planilha menor (12 MB), com telemetria | 44 s | 223 MB |

A diferença de tempo entre as duas últimas é variação da máquina. O arquivo oficial em si ainda não foi enviado
pelo site: o site da Caixa recusa acesso automatizado.

## Acessibilidade

axe-core 4 nas telas inicial, exemplo (orçamento, materiais e quantitativos), envio e modelo enviado,
com 1280 e 390 pixels de largura: nenhuma violação. A ferramenta encontra só parte dos problemas; o
uso por teclado é coberto pelos testes de navegador.
