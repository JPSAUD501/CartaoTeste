# Credit Card Verifier

API REST em `.NET 8` para validar cartoes de credito, identificar bandeira, aplicar o algoritmo de Luhn, persistir o cadastro no `SQL Server`, publicar evento no `RabbitMQ` com `MassTransit` e expor um dashboard visual de teste e monitoramento em tempo quase real.

## Objetivo

O endpoint principal recebe:

- `cardNumber`
- `cardholderName`
- `birthDate`

O fluxo executa:

1. validacao estrutural do payload;
2. normalizacao do numero do cartao;
3. identificacao da bandeira por prefixo e comprimento;
4. validacao pelo algoritmo de Luhn;
5. persistencia do cadastro em banco relacional;
6. publicacao do evento de integracao com outbox;
7. registro de eventos operacionais para o dashboard;
8. consumo do evento por um worker separado.

## Decisoes tecnicas

### Arquitetura

Projetos da solution:

- `CreditCardVerifier.Api`
- `CreditCardVerifier.Application`
- `CreditCardVerifier.Domain`
- `CreditCardVerifier.Infrastructure`
- `CreditCardVerifier.Consumer`

Essa divisao mantem separacao clara de responsabilidades sem inflar o desafio com camadas artificiais.

### MediatR e FluentValidation

- `MediatR` organiza o caso de uso principal como `RegisterCardCommand`.
- `FluentValidation` centraliza validacao de entrada no pipeline da aplicacao.

Isso evita controller anemica e deixa o fluxo explicito e testavel.

### Regra de cartao implementada manualmente

A deteccao da bandeira e o algoritmo de Luhn foram implementados sem bibliotecas de terceiros, conforme o enunciado.

### Persistencia sem armazenar o PAN completo

Mesmo nao sendo exigido explicitamente, a aplicacao nao persiste o numero completo do cartao.

Campos armazenados em `RegisteredCards`:

- `Id`
- `Brand`
- `Bin`
- `Last4`
- `Length`
- `CardholderName`
- `BirthDate`
- `CreatedAtUtc`

Isso reduz exposicao desnecessaria de dado sensivel e demonstra maturidade tecnica.

### Outbox para consistencia

Foi usado `MassTransit` com `Entity Framework Outbox` para garantir consistencia entre banco e evento publicado, evitando os cenarios classicos de:

- gravar no banco e falhar ao publicar;
- publicar e falhar antes de persistir.

### Dashboard operacional dentro da API

O dashboard foi implementado no mesmo projeto da API, sem app frontend separada e sem pipeline `npm`.

Motivos:

- facilita execucao da entrega;
- reduz moving parts;
- melhora a demonstracao tecnica;
- mantem o foco no desafio.

### Monitoramento persistido + SignalR

Para a UI nao depender de parsing de logs, a solucao persiste eventos operacionais em `MonitoringEvents`.

Estagios registrados:

- `request-received`
- `payload-rejected`
- `business-rejected`
- `card-persisted`
- `event-published`
- `event-consumed`

A API carrega o estado inicial do dashboard por endpoints REST e retransmite novos eventos via `SignalR` a partir de um `BackgroundService` que observa o banco em baixa latencia.

Essa abordagem funciona bem com API e consumer separados e deixa o fluxo observavel sem backplane adicional.

## Estrutura do repositorio

```text
src/
  CreditCardVerifier.Api
  CreditCardVerifier.Application
  CreditCardVerifier.Consumer
  CreditCardVerifier.Domain
  CreditCardVerifier.Infrastructure
tests/
  CreditCardVerifier.Application.Tests
  CreditCardVerifier.Domain.Tests
  CreditCardVerifier.IntegrationTests
```

## Regras de cartao implementadas

- `AMEX`: prefixos `34` ou `37`, comprimento `15`
- `Discover`: prefixo `6011`, comprimento `16`
- `MasterCard`: prefixos `51` a `55`, comprimento `16`
- `Visa`: prefixo `4`, comprimento `13` ou `16`

Todos os tipos acima passam pela validacao de Luhn.

## Contrato da API

### Endpoint principal

`POST /api/cards`

### Request

```json
{
  "cardNumber": "4111111111111111",
  "cardholderName": "Maria de Souza",
  "birthDate": "1990-05-20"
}
```

### Resposta de sucesso

Status `201 Created`

```json
{
  "id": "48dbcdd5-af46-48ab-8c4f-151701f7df39",
  "brand": "VISA",
  "maskedCardNumber": "411111******1111",
  "createdAtUtc": "2026-03-13T17:35:55Z"
}
```

### Respostas de erro

- `400 Bad Request`: payload invalido
- `422 Unprocessable Entity`: cartao invalido nas regras de negocio

### Header de correlacao

Toda resposta da API inclui `X-Trace-Id`. O dashboard usa esse valor para correlacionar a timeline da requisicao com os eventos persistidos.

## Contrato do dashboard

### Interface visual

- Dashboard: `http://localhost:8080/dashboard`
- Swagger: `http://localhost:8080/swagger`

### Endpoints de monitoramento

- `GET /api/dashboard/summary`
- `GET /api/dashboard/cards?take=N`
- `GET /api/dashboard/events?take=N`
- Hub SignalR: `/hubs/monitoring`

### O que o dashboard mostra

- formulario para testar o `POST /api/cards`;
- modo de bateria para disparar varios cartoes validos e invalidos em sequencia;
- status HTTP e tempo da chamada;
- bandeira e cartao mascarado;
- timeline do trace em foco;
- ultimos cartoes persistidos;
- feed dos eventos operacionais recentes;
- status de conexao do hub em tempo real.

## Evento publicado

Quando o cadastro e bem-sucedido, a aplicacao publica `CardRegisteredIntegrationEvent` com:

- `CardId`
- `Brand`
- `Bin`
- `Last4`
- `MaskedCardNumber`
- `CardholderName`
- `TraceId`
- `OccurredAtUtc`

O `consumer` consome esse evento, registra em log e persiste o estagio `event-consumed` em `MonitoringEvents`.

## Banco de dados

Tabelas principais:

- `RegisteredCards`
- `MonitoringEvents`
- tabelas do outbox/inbox do `MassTransit`

Migrations:

- `src/CreditCardVerifier.Infrastructure/Persistence/Migrations`

A API e o consumer aplicam migrations automaticamente na subida.

## Como rodar com Docker

### Pre-requisitos

- Docker com suporte a `docker compose`
- WSL com Docker funcional, se voce preferir rodar por Linux

### Subida da stack

Na raiz do repositorio:

```bash
docker compose up --build
```

Em background:

```bash
docker compose up --build -d
```

Via WSL:

```bash
wsl bash -lc "cd /mnt/c/Users/joao.cardoso/GitHub/TesteSEB && docker compose up --build"
```

### O que sobe

O `docker-compose.yml` inicia:

- `api`
- `consumer`
- `sqlserver`
- `rabbitmq`

### Portas

- API: `http://localhost:8080`
- Dashboard: `http://localhost:8080/dashboard`
- Swagger: `http://localhost:8080/swagger`
- RabbitMQ Management: `http://localhost:15672`
- SQL Server: `localhost,1433`

### Credenciais padrao

RabbitMQ:

- usuario: `guest`
- senha: `guest`

SQL Server:

- usuario: `sa`
- senha: `Your_password123`

### Como verificar a stack

```bash
docker compose ps
docker compose logs api
docker compose logs consumer
docker compose logs sqlserver
docker compose logs rabbitmq
```

Estado esperado:

- `sqlserver` healthy
- `rabbitmq` healthy
- `api` running
- `consumer` running

### Teste manual da API

```bash
curl --request POST "http://localhost:8080/api/cards" \
  --header "Content-Type: application/json" \
  --data "{\"cardNumber\":\"4111111111111111\",\"cardholderName\":\"Maria de Souza\",\"birthDate\":\"1990-05-20\"}"
```

### Teste manual do dashboard

1. Abra `http://localhost:8080/dashboard`.
2. Clique em um dos cartoes de exemplo.
3. Execute `Validar agora`.
4. Confira:
   - status HTTP;
   - trace ativo;
   - timeline da operacao;
   - cartao persistido;
   - feed de eventos;
   - consumo do evento.

### Teste da bateria mista

No dashboard:

1. clique em `Rodar bateria` para uma execucao curta;
2. clique em `Rodar bateria intensa` para um lote maior;
3. acompanhe:
   - progresso da fila;
   - total de aceitos e recusados;
   - log resumido por cartao;
   - reflexo do volume no feed operacional e no resumo.

### Como parar

```bash
docker compose down
```

Para remover volumes:

```bash
docker compose down -v
```

## Como rodar localmente sem Docker

Se preferir rodar manualmente:

1. suba um `SQL Server`;
2. suba um `RabbitMQ`;
3. ajuste as configuracoes da API e do consumer;
4. execute:

```bash
dotnet restore
dotnet test
dotnet run --project src/CreditCardVerifier.Api
dotnet run --project src/CreditCardVerifier.Consumer
```

## Testes automatizados

### Execucao

```bash
dotnet test
```

### Cobertura principal

- cartoes exigidos no enunciado;
- casos de borda de formato, bandeira, comprimento e checksum;
- garantia de que o handler so persiste e publica em caso de sucesso;
- respostas `201`, `400` e `422` do endpoint principal;
- endpoints do dashboard;
- persistencia dos eventos operacionais;
- estagio `event-consumed` no ambiente de integracao.

## Validacao final executada

Validacoes executadas nesta entrega:

- `dotnet build CreditCardVerifier.sln`
- `dotnet test CreditCardVerifier.sln`
- migration `AddDashboardMonitoring`
- subida via `docker compose` no WSL
- chamada real ao endpoint retornando `201`
- confirmacao de registro no `SQL Server`
- confirmacao de consumo do evento no `consumer`
- validacao visual do dashboard em `/dashboard`

## Troubleshooting

### API nao responde apos o compose

Verifique:

```bash
docker compose ps
docker compose logs api
docker compose logs sqlserver
docker compose logs rabbitmq
```

### Consumer nao consome na primeira tentativa

Pode acontecer uma tentativa inicial antes do RabbitMQ ficar pronto. A reconexao do barramento ocorre automaticamente.

### Dashboard abre vazio

Isso e esperado em uma stack nova. Rode uma validacao valida ou invalida para popular a timeline e o feed.

### Porta ocupada

Se `8080`, `1433`, `5672` ou `15672` estiverem ocupadas, ajuste o mapeamento em [docker-compose.yml](C:/Users/joao.cardoso/GitHub/TesteSEB/docker-compose.yml).

## Arquivos importantes

- [Program.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Api/Program.cs)
- [CardsController.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Api/Controllers/CardsController.cs)
- [DashboardController.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Api/Controllers/DashboardController.cs)
- [MonitoringBroadcastService.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Api/Dashboard/MonitoringBroadcastService.cs)
- [RegisterCardCommandHandler.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Application/Features/Cards/RegisterCard/RegisterCardCommandHandler.cs)
- [CreditCardNumberValidator.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Domain/Cards/CreditCardNumberValidator.cs)
- [MonitoringEvent.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Domain/Monitoring/MonitoringEvent.cs)
- [DependencyInjection.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Infrastructure/DependencyInjection.cs)
- [docker-compose.yml](C:/Users/joao.cardoso/GitHub/TesteSEB/docker-compose.yml)

## Documentacao complementar

O detalhamento expandido da arquitetura, do fluxo de validacao, da mensageria e do troubleshooting continua em [DOCUMENTACAO_COMPLETA.md](C:/Users/joao.cardoso/GitHub/TesteSEB/DOCUMENTACAO_COMPLETA.md).
