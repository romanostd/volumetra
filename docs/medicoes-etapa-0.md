# Medições da etapa 0

Feitas em 2026-12-26 num contêiner Linux com 4 núcleos e 16 GB, Chrome 159 sem GPU
(WebGL por software), build de produção, tudo na mesma máquina. Servem para comparar
versões, não como tempo do usuário final: não há rede, e uma GPU muda o desenho.

| Arquivo | Elementos | API pronta | Memória da API | Modelo pronto no navegador | Memória da aba |
|---|---|---|---|---|---|
| 142 KB (exemplo do repositório) | 13 | 1,1 s | 118 MB | 2,5 s | 257 MB |
| 10,9 MB | 701 | 3,0 s | 225 MB | 6,2 s | 332 MB |
| 31 MB | 3.656 | 4,7 s | 331 MB | 15,9 s | 387 MB |

- "API pronta" vai do início do contêiner à primeira resposta, com o IFC já lido.
- "Modelo pronto" é a mediana de 3 cargas com cache vazio, incluindo a conversão.
- Consulta por GlobalId depois da primeira: cerca de 2 ms.
- O visualizador baixa sob demanda; a carga inicial da aplicação tem 55 KB comprimidos.
- Os dois arquivos maiores vêm dos testes do web-ifc e não estão no repositório,
  porque a licença deles não foi confirmada.

## Abrir e fechar o modelo

Memória do processo da aba, com o modelo fechado e após coleta de lixo:

| Aberturas | Conversão na página | Conversão em worker descartável |
|---|---|---|
| 1 | 241 MB | 234 MB |
| 10 | 278 MB | 250 MB |
| 20 | 314 MB | 252 MB |
| 40 | 385 MB | 251 MB |

Na página, a memória subia sem parar. Isolando cada parte, só a conversão crescia,
cerca de 3,5 MB por vez, fora do heap do JavaScript. No worker ela estabiliza, e a
reabertura custa cerca de 0,4 s a mais.

Com o arquivo de 10,9 MB, na versão em worker, a memória foi de 280 MB a 459 MB em 15
aberturas e ficou em 460 MB na 18ª. O patamar parece ter chegado, mas são só 18
aberturas; vale repetir na etapa 2.

## Leitura no .NET

Sem o cache de relações inversas do xBIM, o arquivo de 31 MB levava 25,7 s. Com ele,
4,7 s.
