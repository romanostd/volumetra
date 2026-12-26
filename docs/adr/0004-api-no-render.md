# ADR 0004: API no Render e exemplo como arquivo

- Status: aceita
- Data: 2026-12-26
- Substitui a escolha da API no [ADR 0003](0003-hospedagem-perto-de-zero.md)

## Contexto

O Azure recusou a abertura da assinatura, tanto a gratuita quanto a de pagamento por uso.
O custo continua precisando ficar em zero, e o visitante não pode esperar a API acordar
para ver o 3D.

## Decisão

1. **API no plano grátis do Render, na Virgínia.** Sem cartão cadastrado, passar do limite
   suspende o serviço em vez de cobrar. Dá 512 MB e 750 horas por mês.
2. **Banco no Neon, também na Virgínia,** porque o Render não tem região no Brasil e cada
   consulta pagaria a distância entre os dois.
3. **O exemplo vai junto com o site.** A publicação sobe a imagem da API e grava as
   respostas dela nos mesmos caminhos (`api/snapshot.sh`). O front não muda, e os números
   continuam sendo os que o .NET calculou.
4. A imagem é a mesma testada no CI. O deploy só termina quando `/version` devolve o
   commit novo e `/health/ready` alcança o banco.

## Consequências

- A API dorme após 15 minutos e leva cerca de um minuto para acordar. O exemplo não sente
  isso; envio de arquivo e orçamento, nas próximas etapas, vão sentir e precisam avisar.
- O maior IFC medido, de 31 MB, usou 331 MB. Sobra pouco, então o envio de arquivos precisa
  de limite de tamanho.
- Por enquanto o site publicado não chama a API. Isso começa quando houver dado que muda.
- O Bicep do Azure continua no repositório. A variável `API_HOST` escolhe o destino.

## Alternativas descartadas

- **Railway:** grátis, sem cartão e com mais CPU, mas não deixa escolher a região.
- **Koyeb:** exige cartão.
- **Só o exemplo, sem API:** bastaria hoje, mas adiaria os problemas de publicação para a
  etapa em que a API passa a ser necessária.

## Fontes

[Render, plano grátis](https://render.com/docs/free),
[Render, regiões](https://render.com/docs/regions),
[Render, publicar imagem](https://render.com/docs/deploying-an-image),
[Railway](https://docs.railway.com/reference/pricing/free-trial),
[Koyeb](https://www.koyeb.com/docs/faqs/pricing).
