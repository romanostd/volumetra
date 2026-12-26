# ADR 0006: idioma trocado em execução

- Status: proposta
- Data: 2026-12-26

## Contexto

O site é em português e inglês. A solução oficial do Angular, `@angular/localize`, gera um
site por idioma e troca de idioma recarregando a página, o que fecharia o modelo aberto.

## Decisão

Um objeto TypeScript por idioma e um signal com o idioma atual. O português define o tipo,
então faltar um texto em inglês é erro de compilação. Números usam o `Intl` do navegador.
Nomes do IFC sem tradução aparecem como estão no arquivo.

## Consequências

- Trocar de idioma mantém o modelo, a câmera e a seleção. Não há dependência nova.
- Os dois idiomas vão no pacote inicial. São poucos KB; com muitos idiomas ou textos longos,
  valeria carregar um por vez.
- Não há extração automática nem formato para tradutores.
- O endereço é o mesmo nos dois idiomas, então buscadores não enxergam versões separadas.
