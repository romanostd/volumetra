# ADR 0010: preços enviados pela pessoa e orçamento preso à referência

- Status: proposta; o prazo da tabela e o orçamento de arquivo sozinho mudaram no
  [ADR 0017](0017-projetos-guardados.md), e a origem dos preços, no [ADR 0018](0018-sinapi-do-mes.md)
- Data: 2026-12-27

## Contexto

O orçamento usa os custos do SINAPI, publicados todo mês pela Caixa para cada estado e regime de
encargos. Em 27/12/2026, a fonte oficial dizia:

- o livro [Metodologias e Conceitos](https://www.caixa.gov.br/Downloads/sinapi-metodologia/Livro_SINAPI_Metodologias_Conceitos.pdf),
  11ª edição, permite reproduzir o que está nele, com citação da fonte;
- a planilha mensal de preços não traz permissão nenhuma;
- os [termos de uso do site](https://www.caixa.gov.br/termos-de-uso/Paginas/default.aspx) reservam à
  Caixa as informações, salvo indicação em contrário.

A permissão do livro não menciona a planilha. Publicar os preços seria supor uma licença.

## Decisão

1. **O projeto não distribui preços do SINAPI.** A pessoa baixa o arquivo da Caixa e o envia. Só ela
   vê a tabela, que vence em 24 horas.
2. **Os exemplos usam uma tabela inventada,** identificada como tal na tela. Um teste impede publicar
   com a API uma tabela que não seja fictícia.
3. **Referência é fonte, UF, mês e regime.** O orçamento guarda qual usa desde a primeira
   composição. Tabela mais nova não muda um orçamento existente; trocar é escolha da pessoa.
4. **Dinheiro é `decimal`, e só a API multiplica preço.** A quantidade é arredondada em duas casas, com o meio
   para cima, e multiplicada pelo custo unitário. O que está na tela refaz a conta.
5. **Só as escolhas são gravadas.** Quantidades e custos são recalculados a cada pedido.
6. **O que não tem custo diz por quê:** sem quantidade, sem preço ou fora da tabela. A Caixa grava 0
   quando falta preço, e esse 0 é lido como ausência.
7. **Composição só entra com confirmação.** Uma sugestão por IA preencheria a busca e passaria pela
   mesma confirmação. Ficou de fora porque exige chave paga.
8. **Os materiais saem dos insumos de cada composição.** A API abre as composições auxiliares até
   chegar aos insumos. O site multiplica pelas quantidades do todo ou da seleção e soma em centavos
   os custos que a API já calculou, então a troca é imediata e funciona sem a API nos exemplos.
9. **Arquivo sozinho e projeto usam o mesmo cálculo.** Cada escolha aponta para o modelo e para a
   linha dele, e a chave da linha vem de classe, tipo e material. Ela resiste a mudar os elementos.
   Se a linha sai do projeto, a escolha aparece com aviso e fora do total, em vez de sumir.

## Consequências

- Quem quer preço real precisa de um passo a mais, e os exemplos não servem para orçar.
- Se a Caixa mudar as colunas da planilha, o envio é recusado em vez de ler errado.
- O custo da linha é repartido entre os elementos pela quantidade de cada um. Cada parte é arredondada, e a soma
  delas pode diferir do total da linha por centavos.
- O orçamento aponta para a importação ou o projeto com chave estrangeira entre schemas. Apagar o
  dono apaga o orçamento, mas separar os módulos em bancos diferentes exigiria outra forma de limpeza.
- O custo da seleção soma elementos já arredondados. Por isso, escolher tudo pode dar centavos de
  diferença do total.
- Se a aba Analítico da planilha mudar, os custos continuam e só a lista de materiais falta.
- O total é custo direto, sem BDI.

## Alternativas descartadas

- **Publicar a tabela citando a fonte:** muitos projetos fazem, mas a permissão não está escrita.
  Uma confirmação da Caixa muda esta decisão.
- **Baixar da Caixa pelo servidor:** o site dela recusa acesso automatizado.
- **Calcular no navegador:** daria resposta imediata, mas com ponto flutuante e a regra em dois lugares.
