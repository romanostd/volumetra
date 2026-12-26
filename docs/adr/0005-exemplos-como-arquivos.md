# ADR 0005: exemplos como arquivos versionados

- Status: proposta
- Data: 2026-12-26

## Contexto

Quem visita o site precisa abrir um modelo com um clique, mesmo com a API dormindo. Converter
o IFC no navegador é lento e pesado: o do prédio tem 44 MB. E a quantidade mostrada tem de
ser a que o .NET lê, não uma segunda leitura feita em JavaScript.

## Decisão

1. Cada exemplo é uma pasta estática com o 3D já convertido (`model.frag`) e as quantidades
   (`elements.json`), gerados por `samples/build-examples.sh` e guardados no Git.
2. O `elements.json` é a resposta da própria API. O CI gera de novo e falha se diferir.
3. O navegador baixa a lista inteira uma vez. Clicar não faz requisição.
4. Os testes no navegador conferem que todo elemento do JSON com geometria existe no 3D. É o
   que garante que os dois arquivos vieram do mesmo IFC.

## Consequências

- O prédio passa de 44 MB para 3,5 MB, e a publicação do site não depende da imagem da API.
- O repositório ganha cerca de 8 MB, e mais a cada conversão nova. Por isso o script não
  refaz um `model.frag` que já existe.
- O CI baixa dois IFCs do GitHub. Se a origem sumir, a conferência falha e será preciso
  hospedar uma cópia.
- A conversão de IFC em worker (ADR 0001) fica sem uso até a etapa 3, de envio de arquivos.

## Alternativas descartadas

- **Gravar as respostas da API ao publicar**, como na 0.1.0: exige subir a imagem para
  publicar o site, um arquivo por elemento (seriam 1.762 no prédio) e deixa o
  desenvolvimento local diferente do publicado.
- **Gerar tudo a cada build:** sem binário no Git, mas todo `npm start` precisaria de .NET.
