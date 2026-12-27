# ADR 0012: modelos federados

- Status: proposta; o vencimento do projeto (item 3) mudou no [ADR 0017](0017-projetos-guardados.md)
- Data: 2026-12-27

## Contexto

Numa obra, cada disciplina entrega o seu IFC. Para medir o conjunto é preciso abrir os arquivos
juntos, no mesmo lugar, e não somar duas vezes o que aparece em mais de um. No conjunto de exemplo
da buildingSMART, a chaminé está na arquitetura, na estrutura e nas instalações com o mesmo
`GlobalId`, e o telhado está em duas delas.

## Decisão

1. **Um projeto agrupa importações que já existem.** Guarda só o nome e a lista de modelos, na ordem
   escolhida. A leitura de cada IFC não muda.
2. **O elemento é identificado por modelo e `GlobalId`.** Isso amplia o ADR 0001.
3. **O projeto vence com o primeiro dos seus arquivos.** Se um modelo sumisse antes dos outros, o
   total diminuiria sem ninguém pedir.
4. **`GlobalId` repetido conta uma vez.** No IFC ele identifica o objeto, então a repetição é o mesmo
   objeto exportado duas vezes. Vale o primeiro modelo que traz quantidade. O site lista cada
   repetição, avisa quando as quantidades divergem e deixa contar todas, para o caso de arquivos
   copiados, como duas torres iguais.
5. **Sobreposição no espaço só gera aviso.** Mesma classe, arquivos e `GlobalId` diferentes, e 70% do
   menor volume em comum pode ser a mesma parede desenhada por duas equipes. Pode também não ser: o
   site mostra o par e mantém os dois no total.
6. **Ocultar um modelo muda o 3D, não a conta.** Enquanto houver modelo oculto, o site avisa que ele
   continua nos totais.
7. **Alinhamento.** Vale a origem gravada em cada arquivo. Se dois arquivos trazem `IfcMapConversion`
   no mesmo sistema de coordenadas, em metros, a diferença entre eles é aplicada. Modelos que mesmo
   assim ficam longe um do outro geram um aviso.
8. **A cota passa a ser por volume.** Eram 3 arquivos de até 30 MB por visitante; agora são até 10
   arquivos que somem 90 MB. O teto diário vai de 30 para 60 arquivos, no pior caso 720 MB
   compactados, abaixo do 1 GB gratuito do banco.

## Consequências

- O takeoff do projeto é a lista de takeoffs dos modelos, já sem as repetições. Orçar o projeto é
  orçar as linhas de todos eles.
- A sobreposição é calculada no navegador, porque o servidor não lê a geometria (ADR 0008). Ela usa
  a caixa de cada elemento, então paredes na diagonal podem gerar aviso falso.
- A ordem dos modelos importa: ela decide qual arquivo conta quando os dois trazem quantidade.

## Alternativas descartadas

- **Juntar os IFCs num arquivo só:** perde de que disciplina veio cada peça e repete a leitura.
- **Descontar sozinho o que se sobrepõe:** é uma suposição, e mudaria o custo em silêncio.
- **Guardar o conjunto só no endereço da página:** dispensaria a tabela, mas o orçamento não teria a
  que se prender.
