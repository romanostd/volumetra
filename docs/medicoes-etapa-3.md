# Medições da etapa 3

Feitas em 2026-12-26 com a imagem de produção e o Postgres em contêineres na mesma máquina, sem
rede no meio. A API ficou limitada a 512 MB, como na hospedagem, e à CPU indicada; 0,1 é a do
[plano gratuito do Render](https://render.com/docs/compute-plans). Os arquivos passam de propósito do limite de 30 MB.

| Arquivo | CPU | Subir a API | Conferir e gravar o envio | Do envio ao resultado | Pico de memória |
|---|---|---|---|---|---|
| 44 MB (prédio), 9,1 MB compactado | 0,1 | 5,5 s | 16,4 s | 60,9 s | 287 MB |
| 53 MB (casa), 10,5 MB compactado | 0,1 | 5,0 s | 17,4 s | 47,2 s | 258 MB |

## Queda no meio

Com o arquivo de 44 MB, 0,5 CPU e reserva de 20 segundos, a API foi encerrada com `SIGKILL` aos 30%
da leitura. A instância seguinte esperou a reserva vencer, recomeçou e terminou 29 segundos depois
do envio, na segunda tentativa, com os mesmos 1.762 elementos.

## Ler sem a geometria

Fora do contêiner, sem limite de memória. Os elementos e as quantidades saem idênticos.

| Arquivo | Entidades | CPU | Pico de memória |
|---|---|---|---|
| 44 MB, completo | 770.172 | 3,8 s | 476 MB |
| 44 MB, sem geometria | 91.802 | 1,8 s | 352 MB |
| 53 MB, completo | 1.026.311 | 3,8 s | 553 MB |
| 53 MB, sem geometria | 7.980 | 1,3 s | 328 MB |
