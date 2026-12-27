# ADR 0017: projetos guardados, sem cadastro

- Status: proposta
- Data: 2026-12-27

## Contexto

Tudo o que a pessoa enviava sumia em 24 horas. Agora ela cria um projeto, importa os modelos que
quiser e volta depois. O custo precisa continuar zero: o plano gratuito do
[Neon](https://neon.com/docs/introduction/plans) dá 1 GB de banco e 5 GB de tráfego por mês.

## Decisão

1. **Tudo entra por um projeto,** que começa vazio e recebe até 10 modelos. O orçamento de arquivo
   solto deixou de existir.
2. **O projeto fica guardado por 90 dias desde a última vez que foi aberto.** Sem cadastro, ninguém
   avisa que desistiu; o prazo é o que devolve o espaço. Abrir recomeça a contagem.
3. **O modelo vive enquanto algum projeto o usa.** Remover o modelo ou apagar o último projeto apaga
   as quantidades na hora. Envio que não entrou em projeto vence em 24 horas.
4. **O servidor guarda o resultado da leitura, e o navegador guarda o 3D.** Continua valendo o
   [ADR 0008](0008-sem-armazenamento-de-arquivos.md). Se o navegador descartar o 3D, importar o
   mesmo arquivo o traz de volta sem gastar outro envio.
5. **A cota de envios saiu da tabela de importações.** A tabela `uploads` guarda visitante, rede e
   tamanho por 24 horas. Assim apagar um modelo não devolve o envio, e o código da rede continua
   sendo esquecido no mesmo prazo do [ADR 0014](0014-limites-de-uso.md).
6. **Há um teto de 300 MB para as quantidades de todos.** Ao atingi-lo, envio novo é recusado com o
   motivo, e os projetos existentes seguem funcionando.
7. **A tabela de preços em uso dura como o projeto.** Ela continua visível só para quem a enviou
   ([ADR 0010](0010-custos-e-orcamento.md)). Se faltar, o orçamento explica e pede outra tabela, com as
   composições preservadas.
8. **Arquivo lido por versão anterior é relido na mesma importação.** O projeto e o orçamento
   apontam para ela, então não podem perder a referência.

## Consequências

- Custo zero, sem senha nem dado pessoal para proteger.
- O projeto pertence ao navegador. Em outro computador, ou depois de limpar os dados, ele não aparece.
- Alguém insistente pode encher os 300 MB em alguns dias. A cota por rede e a do site tornam isso
  lento, e o teto evita que o banco pare.
- A página inicial só chama a API para quem já criou projeto. Visitas comuns não a acordam.

## Quando rever

Se for preciso abrir o projeto em outro aparelho ou compartilhá-lo. Isso pede login e um
armazenamento de arquivos para o 3D.

## Alternativas descartadas

- **Login:** resolve o acesso em outro aparelho, mas traz dado pessoal e afasta quem só quer testar.
- **Guardar tudo no navegador:** a leitura das quantidades e o cálculo do orçamento são da API.
- **Guardar sem prazo:** sem cadastro, projeto abandonado ocuparia o banco para sempre.
- **Apagar o projeto mais antigo quando faltar espaço:** quebraria o prazo prometido a quem o criou.
