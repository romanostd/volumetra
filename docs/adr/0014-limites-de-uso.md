# ADR 0014: limites de uso em duas camadas

- Status: proposta; a contagem de envios ganhou tabela própria no [ADR 0017](0017-projetos-guardados.md)
- Data: 2026-12-27

## Contexto

O site é público, sem cadastro, e roda em planos gratuitos com 0,1 CPU, 512 MB e 1 GB de banco. A
cota por visitante depende de um código no navegador, e limpar os dados do navegador dava outra cota.
A API dorme e reinicia, então contar só em memória também não basta.

## Decisão

1. **O que custa caro é contado no banco.** Envios têm teto por visitante (10), por rede (20) e do
   site inteiro (60) em 24 horas. O teto por rede é o dobro do teto por visitante porque escritórios e
   escolas dividem o mesmo endereço.
2. **O que é só insistência é contado em memória.** Cada rede tem 300 pedidos por minuto e 40 envios
   por hora, incluindo os recusados. Reiniciar a API zera essa conta, e isso é aceitável.
3. **O endereço IP não é guardado.** O banco recebe um HMAC dele, com chave derivada da conexão do
   banco, e o apaga junto com o envio. Uma cópia do banco, sozinha, não revela os endereços. O site
   informa isso a quem envia.
4. **Rede é um IPv4 ou um bloco /64 de IPv6,** que é o que um cliente costuma receber.
5. **O endereço vem do cabeçalho que a hospedagem controla:** `CF-Connecting-IP` no Render, e o último
   valor de `X-Forwarded-For` no Azure. O que a pessoa escrever antes é ignorado.
6. **Sem endereço público, não há limite por rede.** Se a hospedagem mudar o cabeçalho, os outros tetos
   continuam valendo, em vez de todos os visitantes dividirem uma cota só.
7. **Tudo é configurável** em `appsettings.json` ou por variável de ambiente, como `Imports__PerDay`.

## Consequências

- Trocar a senha do banco zera a contagem por rede.
- Quem troca de rede ainda ganha outra cota. O teto do site continua protegendo o banco.
- Num evento com muita gente na mesma rede, o vigésimo primeiro envio é recusado, com o motivo na tela.
- As tabelas de preço vencidas são apagadas de hora em hora enquanto a API está acordada, e não só
  quando alguém envia outra.

## Alternativas descartadas

- **CAPTCHA ou cadastro:** atrapalham quem só quer experimentar.
- **Redis para os contadores:** mais um serviço para manter, e o Postgres já guarda o que importa.
