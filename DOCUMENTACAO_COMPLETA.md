# Documentacao Completa

## Visao geral

Esta solucao implementa o desafio de validacao de cartao de credito com foco em codigo limpo, comportamento deterministico, consistencia transacional e demonstracao visual forte.

O objetivo foi manter o escopo central do desafio intacto e elevar a qualidade da entrega com:

- regra de cartao implementada manualmente;
- persistencia relacional;
- mensageria com outbox;
- testes automatizados por camada;
- dashboard de teste e monitoramento ao vivo.

## Arquitetura

### CreditCardVerifier.Api

Responsabilidades:

- expor `POST /api/cards`;
- traduzir erros para `400` e `422`;
- expor o dashboard em `/dashboard`;
- fornecer endpoints REST de monitoramento;
- publicar atualizacoes em tempo real via `SignalR`.

Pontos importantes:

- `Swagger` habilitado;
- `ProblemDetails` configurado;
- middleware para adicionar `X-Trace-Id`;
- filtro para registrar `payload-rejected` quando o model binding falha;
- `BackgroundService` para retransmitir eventos do banco para o hub.

### CreditCardVerifier.Application

Responsabilidades:

- modelar o caso de uso `RegisterCardCommand`;
- validar o request com `FluentValidation`;
- orquestrar persistencia e publicacao do evento;
- depender apenas de abstracoes.

Pontos importantes:

- `MediatR` organiza o fluxo;
- `ValidationBehavior` evita validacao espalhada;
- o handler registra estagios operacionais relevantes na mesma unidade de trabalho.

### CreditCardVerifier.Domain

Responsabilidades:

- conter a regra de negocio pura;
- identificar bandeira por prefixo e comprimento;
- aplicar o algoritmo de Luhn;
- definir entidades persistidas;
- definir a linguagem do monitoramento.

Objetos principais:

- `CreditCardNumberValidator`
- `LuhnValidator`
- `RegisteredCard`
- `MonitoringEvent`
- `MonitoringStage`
- `MonitoringSeverity`

### CreditCardVerifier.Infrastructure

Responsabilidades:

- configurar `EF Core` com `SQL Server`;
- implementar persistencia;
- configurar `MassTransit`;
- aplicar `Entity Framework Outbox`;
- aplicar migrations automaticamente.

Pontos importantes:

- `CardRegistrationDbContext` centraliza `RegisteredCards`, `MonitoringEvents` e tabelas de outbox/inbox;
- `MonitoringEventRecorder` suporta gravacao imediata e em fila transacional;
- `AddPersistence` permite reaproveitar o mesmo banco tanto na API quanto no consumer.

### CreditCardVerifier.Consumer

Responsabilidades:

- consumir `CardRegisteredIntegrationEvent`;
- registrar o consumo em log;
- persistir o estagio `event-consumed`.

O consumer foi mantido enxuto de proposito: o foco e provar o fluxo ponta a ponta sem virar uma segunda aplicacao cheia de responsabilidade acidental.

## Fluxo funcional

### Cadastro do cartao

1. A API recebe `cardNumber`, `cardholderName` e `birthDate`.
2. O middleware registra `request-received`.
3. O `model binding` e o pipeline de `FluentValidation` validam o payload.
4. Se houver falha de payload, a API registra `payload-rejected` e responde `400`.
5. O handler normaliza o numero, detecta a bandeira e executa o algoritmo de Luhn.
6. Se houver falha de regra de negocio, a API registra `business-rejected` e responde `422`.
7. Se tudo estiver valido, o handler cria `RegisteredCard`.
8. O handler enfileira `card-persisted` e `event-published` na mesma unidade de trabalho.
9. O handler publica `CardRegisteredIntegrationEvent` com `MassTransit`.
10. O `SaveChanges` persiste o cadastro e o outbox.
11. O `MassTransit` entrega o evento no `RabbitMQ`.
12. O consumer recebe o evento e grava `event-consumed`.
13. O dashboard passa a refletir todo o fluxo via API REST e `SignalR`.

### Dashboard

1. O browser carrega `/dashboard`.
2. A pagina busca estado inicial em:
   - `GET /api/dashboard/summary`
   - `GET /api/dashboard/cards`
   - `GET /api/dashboard/events`
3. A pagina abre conexao com `/hubs/monitoring`.
4. O `MonitoringBroadcastService` observa novos `MonitoringEvents`.
5. Cada novo evento e publicado para o hub como `monitoring-event`.
6. A UI atualiza:
   - conexao;
   - timeline;
   - feed operacional;
   - cards recentes;
   - resumo agregado.

## Regras de cartao implementadas

- `AMEX`: prefixos `34` ou `37`, comprimento `15`
- `Discover`: prefixo `6011`, comprimento `16`
- `MasterCard`: prefixos `51` a `55`, comprimento `16`
- `Visa`: prefixo `4`, comprimento `13` ou `16`

Todos os tipos acima passam pela validacao de Luhn.

## Contrato da API

### Request

```json
{
  "cardNumber": "4111111111111111",
  "cardholderName": "Maria de Souza",
  "birthDate": "1990-05-20"
}
```

### Success `201 Created`

```json
{
  "id": "7cb2f8c4-6d34-4307-a52d-eef7f64b2ae2",
  "brand": "VISA",
  "maskedCardNumber": "411111******1111",
  "createdAtUtc": "2026-03-13T12:00:00Z"
}
```

### Error `400 Bad Request`

Payload invalido, como:

- data futura;
- nome insuficiente;
- caracteres invalidos;
- falha de bind ou JSON malformado.

### Error `422 Unprocessable Entity`

Cartao com falha de regra de negocio:

- bandeira desconhecida;
- comprimento incompativel;
- checksum Luhn invalido.

### Header de correlacao

Todas as respostas incluem:

```http
X-Trace-Id: <valor>
```

Esse valor e usado para correlacionar a linha do tempo do dashboard.

## Contrato do evento

Evento publicado:

```json
{
  "cardId": "guid",
  "brand": "VISA",
  "bin": "411111",
  "last4": "1111",
  "maskedCardNumber": "411111******1111",
  "cardholderName": "Maria de Souza",
  "traceId": "0HNK165M7G28M:00000001",
  "occurredAtUtc": "2026-03-13T12:00:00Z"
}
```

Motivos para incluir `traceId` e `maskedCardNumber` no evento:

- melhorar rastreabilidade ponta a ponta;
- permitir monitoramento sem recomputar dados;
- manter o consumer simples e observavel.

## Persistencia

### RegisteredCards

Campos armazenados:

- `Id`
- `Brand`
- `Bin`
- `Last4`
- `Length`
- `CardholderName`
- `BirthDate`
- `CreatedAtUtc`

### MonitoringEvents

Campos armazenados:

- `Id`
- `TraceId`
- `Source`
- `Stage`
- `Severity`
- `CardId`
- `Brand`
- `MaskedCardNumber`
- `Message`
- `OccurredAtUtc`

### Decisao de seguranca

O PAN completo nao e salvo. A aplicacao valida o numero recebido, mas persiste apenas o necessario para rastreabilidade e auditoria.

## Mensageria

Foi utilizado `MassTransit` com `Entity Framework Outbox`.

Beneficios concretos:

- o evento nao e perdido se a transacao falhar;
- o banco e a mensageria ficam consistentes;
- a demonstracao do desafio fica tecnicamente mais forte.

## Dashboard e UX

Direcao visual adotada:

- `control room editorial`
- paleta quente com neutros tingidos
- tipografia forte para hierarquia
- layout assimetrico
- atualizacao ao vivo sem parecer painel corporativo generico

Decisoes guiadas pelas skills pedidas:

- `frontend-design`: evitar grid de cards generico e visual de template
- `colorize`: usar cor com funcao sem cair em azul-roxo padrao
- `bolder`: criar uma hero operacional memoravel
- `clarify`: microcopy curta, direta e orientada a acao
- `audit`: checar contraste, foco visivel, responsividade e motion controlado

### Criterios de qualidade aplicados

- foco visivel em inputs e botoes;
- labels explicitas em vez de placeholder sozinho;
- contraste alto entre texto e fundo;
- animacoes apenas com `transform` e `opacity`;
- fallback para `prefers-reduced-motion`;
- layout responsivo sem amputar funcionalidade no mobile.

## Testes automatizados

### Dominio

- cartoes exigidos pelo desafio;
- cartao desconhecido;
- caracteres invalidos;
- numero formatado com espacos e hifens;
- comprimento invalido para bandeira conhecida.

### Aplicacao

- handler persiste e publica quando o cartao e valido;
- handler nao persiste nem publica quando o cartao e invalido;
- validator rejeita data futura e caracteres indevidos;
- eventos operacionais transacionais sao enfileirados apenas no fluxo valido.

### Integracao

- `POST /api/cards` retorna `201`, persiste e publica;
- `POST /api/cards` retorna `400` em falha de payload;
- `POST /api/cards` retorna `422` em falha de negocio;
- `MonitoringEvents` registra os estagios esperados;
- endpoints do dashboard retornam estado consistente;
- `event-consumed` aparece no fluxo de integracao.

## Docker

O `docker-compose.yml` sobe:

- `api`
- `consumer`
- `sqlserver`
- `rabbitmq`

As images da API e do consumer usam build multi-stage com `.NET 8`.

Pontos importantes:

- a API recebe `ConnectionStrings__SqlServer` e configuracao do `RabbitMQ`;
- o consumer recebe o mesmo `ConnectionStrings__SqlServer`, pois tambem grava `MonitoringEvents`;
- ambos aplicam migrations automaticamente ao subir.

## Evidencia de validacao

Validacoes executadas:

- `dotnet build CreditCardVerifier.sln`
- `dotnet test CreditCardVerifier.sln`
- geracao da migration `AddDashboardMonitoring`
- subida via `docker compose` no WSL
- chamada real ao endpoint principal com `201 Created`
- retorno real de `X-Trace-Id`
- confirmacao de `RegisteredCards = 1` em `SQL Server`
- confirmacao do log `CardRegisteredIntegrationEvent consumed`
- confirmacao de `consumedEvents = 1` em `GET /api/dashboard/summary`

## Troubleshooting

### A API tenta criar o banco e recebe "already exists"

Esse cenario pode acontecer quando API e consumer inicializam muito perto um do outro. A extensao de migrations usa retry, e a subida converge sem quebrar a stack.

### O dashboard abre vazio

Comportamento esperado em ambiente novo. O feed e a timeline aparecem depois da primeira validacao.

### Os testes de integracao nao usam SQL Server real

Isso foi intencional. Eles usam `SQLite in-memory` e `MassTransit InMemory` para serem rapidos e deterministas. A validacao com infraestrutura real fica coberta pela subida via Docker.

### Os containers no WSL podem encerrar apos a sessao

Durante esta entrega houve comportamento intermitente do ambiente Docker/WSL apos a inicializacao dos containers. Mesmo assim, a prova funcional foi executada dentro da propria sessao WSL: subida, chamada HTTP, consulta no SQL Server e consumo do evento.

## Observacoes finais

- O escopo foi mantido alinhado ao desafio.
- Nao foram adicionados endpoints administrativos, autenticacao ou UI paralela.
- O diferencial visual foi mantido utilitario, nao decorativo.
- O foco final permaneceu em clareza, consistencia e demonstração tecnica forte.
