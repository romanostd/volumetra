# Modelos de exemplo

| Exemplo | Origem | Licença |
|---|---|---|
| `house` | [andrewisen/bim-whale-ifc-samples](https://github.com/andrewisen/bim-whale-ifc-samples/tree/595fa90e3af7120d004fcb37a79d8657f1d1c9c2), `BasicHouse.ifc` | © 2020 André "MG" Wisén, [MIT](../web/public/examples/house/LICENSE.txt) |
| `building` | mesmo repositório, `AdvancedProject.ifc` | © 2020 André "MG" Wisén, [MIT](../web/public/examples/building/LICENSE.txt) |
| `missing-data` | [buildingSMART/Sample-Test-Files](https://github.com/buildingSMART/Sample-Test-Files/tree/5030f652e85d3e679b392fcb38bfa3328d6d9f79), `IFC 4.0.2.1 (IFC 4 ADD2 TC1)/Simple-Scene/Building-Architecture.ifc` | © buildingSMART International Ltd., [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `federated` | mesma pasta: `Building-Architecture.ifc`, `Building-Structural.ifc`, `Building-Hvac.ifc` e `Building-Landscaping.ifc` | © buildingSMART International Ltd., [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |

Os arquivos `building-*.ifc` foram apenas renomeados. Os dois do Revit, com 53 e 44 MB, e o
paisagismo não ficam no repositório: `examples.json` guarda o endereço, preso a um commit, e o SHA-256.

`build-examples.sh` transforma cada IFC em `web/public/examples/<id>`:

- `takeoff.json`: elementos, quantidades e totais de cada modelo e o que se repete entre eles, no
  formato que a API usa para projetos;
- `budget.json`: o orçamento, com as composições escolhidas em `budgets/<id>.json` e preços
  inventados. Só existe quando há esse arquivo de escolhas;
- `<modelo>.frag`: o 3D convertido. Para converter de novo, apague o arquivo antes.

Ele também copia a arquitetura, a estrutura e a climatização para `web/public/sample*.ifc`, os
arquivos que a página de envio oferece.

As imagens `preview.webp` são capturas do próprio visualizador.

## O que os arquivos trazem de estranho

Nos dois modelos do Revit 2021:

- toda parede tem `NetVolume` e `NetSideArea` gravados duas vezes. Uma das vezes é o valor bruto, em
  mm³ ou mm², mas declarado como m³ ou m²;
- lajes têm `NetArea` perto do dobro da área e `GrossVolume` mil vezes maior; montantes também têm o
  `GrossVolume` mil vezes maior;
- a área de portas e janelas não é altura × largura;
- na escada que se repete nos andares, cada peça traz o volume da escada inteira.

O [ADR 0009](../docs/adr/0009-quantidades-do-ifc.md) diz como cada caso é tratado.
