# ADR 0019: composições sugeridas por regras, e a pessoa confirma

- Status: proposta
- Data: 2026-12-27

## Contexto

Com os preços do SINAPI prontos na API ([ADR 0018](0018-sinapi-mensal.md)), ainda faltava ligar cada
linha do modelo a uma composição. São mais de 10 mil, e escolher uma a uma afasta quem só quer ver
quanto custa a obra.

## Decisão

1. **Regras explícitas no código.** Classe do IFC, palavras do material ou do tipo (em português,
   inglês e alemão) e espessura da camada levam a um código do SINAPI. Cada regra tem palavras que a
   impedem, e a espessura tem tolerância.
2. **Na dúvida, sem preço.** Parede sem camada reconhecida, material misturado sem espessura ou porta
   sem largura ficam em "Linhas sem composição".
3. **A sugestão entra no total e se declara.** A tela mostra quantas são, quanto somam e qual texto do
   arquivo levou a cada uma. A pessoa confirma, confirma todas ou remove.
4. **Só a resposta é gravada.** A sugestão é calculada a cada leitura; confirmada vira escolha, e
   removida não volta. Melhorar uma regra não mexe no que a pessoa já respondeu.
5. **Só com o SINAPI.** Os códigos são dele. Tabela inventada não recebe sugestão.

## Consequências

- O orçamento cobre o que está modelado. Concreto vem sem fôrma nem aço, e isso está escrito na tela.
- Modelo com material genérico recebe poucas sugestões. É o resultado certo: falta informação no arquivo.
- Se a Caixa trocar um código, a sugestão some em vez de errar, porque código, unidade e preço são
  conferidos na tabela do mês.

## Alternativas descartadas

- **Modelo de linguagem:** exige chave paga, e a mesma entrada poderia dar respostas diferentes.
- **Busca por semelhança de texto:** sempre encontra algo, inclusive quando não deveria.
- **Gravar tudo como escolhido:** esconderia que ninguém conferiu.
