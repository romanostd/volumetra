# ADR 0002: monólito modular, um projeto por módulo

- Status: proposta
- Data: 2026-12-26

## Contexto

O sistema tem quatro assuntos com ritmos de mudança diferentes: modelos, quantitativos,
custos e orçamentos. É mantido por uma pessoa e roda em uma réplica que escala a zero.

## Decisão

1. Uma aplicação só, com um projeto .NET por módulo em `api/src/Modules`. O que não faz
   parte do contrato do módulo é `internal`, e o compilador garante isso.
2. As dependências permitidas são poucas e têm sentido único:

   ```
   Budgets ──> Takeoff ──> Models
      └──────> Costs
   ```

3. Um teste lê os `.csproj` e falha se aparecer uma seta fora desse desenho. Mudar o
   desenho exige mudar o teste, o que torna a decisão visível na revisão.
4. `Volumetra.Api` só monta os módulos e cuida do que é da web: erros, CORS e saúde.

## Consequências

- Custos não conhece IFC, então pode ser testado e explicado sem 3D.
- O leitor de IFC está inteiro em Models. Na etapa 4, a parte de quantidades passa para
  Takeoff, e hoje os outros três módulos só têm o ponto de registro.
- Os módulos podem compartilhar uma transação do Postgres. É mais simples, mas nada além
  da disciplina impede um módulo de ler a tabela do outro. A etapa 3, que cria as
  primeiras tabelas, deve usar um schema por módulo.
- O teste cobre módulos, não camadas. A regra "domínio sem framework" ganha teste quando
  houver domínio.

## Alternativas descartadas

- **Pastas num projeto só:** menos arquivos, mas `internal` deixaria de separar os módulos.
- **Microsserviços:** rede, várias publicações e consistência eventual sem nenhum ganho
  para uma réplica e uma pessoa.
- **Biblioteca de testes de arquitetura (ArchUnitNET):** para uma regra só, 20 linhas
  bastam. Volta à mesa quando houver camadas.
