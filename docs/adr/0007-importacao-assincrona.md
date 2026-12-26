# ADR 0007: importação assíncrona com a fila no Postgres

- Status: proposta
- Data: 2026-12-26

## Contexto

Ler um IFC grande leva perto de um minuto na CPU da hospedagem gratuita. A API roda em uma
instância, dorme após 15 minutos e pode ser reiniciada a qualquer momento. O banco também
dorme, e consultá-lo sem parar gastaria as horas gratuitas dele.

## Decisão

1. **A fila é a tabela de importações.** Arquivo e pedido são gravados na mesma transação,
   então não existe envio aceito e perdido.
2. **Um sinal em memória acorda o processamento.** O banco só é consultado quando a API sobe,
   quando chega um envio e quando uma reserva ou um prazo vence.
3. **Reserva com prazo.** Quem processa reserva a importação por 2 minutos e renova enquanto lê.
   Se cair, a próxima instância recomeça quando a reserva vence. Na terceira queda a importação é
   encerrada: um arquivo que derruba a API não pode derrubá-la para sempre.
4. **O número da tentativa protege o resultado.** Só grava quem ainda é dono da tentativa atual.
5. **O banco garante as regras.** Um índice único por visitante e SHA-256 torna o reenvio
   idempotente. Outro, parcial, permite uma única importação em processamento.
6. **Progresso por Server-Sent Events,** saído da memória. Ao conectar, o navegador recebe
   primeiro o estado salvo, então reconectar basta para se recuperar de qualquer queda.

## Consequências

- Os avisos não cruzam instâncias. Com mais de uma réplica, seria preciso o `LISTEN/NOTIFY` do
  Postgres ou um serviço de mensagens.
- A publicação põe duas versões no ar por instantes. A reserva e os índices cobrem isso, e um
  teste sobe duas instâncias sobre o mesmo banco.
- Uma queda atrasa a importação em até 2 minutos.
- O visitante é um número sorteado no navegador. Limpar os dados do site zera a cota dele; quem
  protege a hospedagem é o teto diário global. Limite por IP fica para a etapa 6.

## Alternativas descartadas

- **Hangfire ou Quartz:** consultam o banco em intervalos, o que não o deixa dormir.
- **Fila em memória:** perderia os envios a cada reinício.
- **Serviço de filas:** mais um fornecedor, para uma instância que processa um arquivo por vez.
- **WebSocket ou SignalR:** a conversa só tem um sentido.
