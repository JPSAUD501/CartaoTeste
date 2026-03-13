# Documentacao Completa

## Visao geral

Esta solucao implementa o desafio de validacao de cartao de credito com foco em qualidade de codigo, clareza arquitetural e comportamento deterministico. O objetivo foi manter o escopo estritamente alinhado ao desafio, mas com acabamento de nivel especialista.

## Arquitetura

### API

- Exposicao do endpoint REST `POST /api/cards`.
- Traducao de erros de validacao para `400 Bad Request`.
- Traducao de falhas de regra de negocio para `422 Unprocessable Entity`.
- Swagger habilitado para inspecao e teste rapido.

### Application

- Orquestra o caso de uso `RegisterCardCommand`.
- Usa `MediatR` para o fluxo de comando.
- Usa `FluentValidation` via pipeline behavior para validar a entrada antes da regra de negocio.
- Trabalha apenas com abstracoes de persistencia e publicacao.

### Domain

- Contem a regra de identificacao da bandeira por prefixo.
- Contem a regra de comprimento permitido por bandeira.
- Contem a implementacao propria do algoritmo de Luhn.
- Contem a entidade persistida `RegisteredCard`.

### Infrastructure

- Implementa `Entity Framework Core` com `SQL Server`.
- Implementa o repositorio de cadastro.
- Configura `MassTransit` com `RabbitMQ`.
- Usa `Entity Framework Outbox` para garantir consistencia entre gravacao e publicacao do evento.
- Aplica migration automaticamente na inicializacao da API.

### Consumer

- Servico separado que consome `CardRegisteredIntegrationEvent`.
- Mantido propositalmente enxuto para comprovar o fluxo ponta a ponta do diferencial sem inflar escopo.

## Fluxo do caso de uso

1. A API recebe `cardNumber`, `cardholderName` e `birthDate`.
2. `FluentValidation` valida estrutura e consistencia basica do payload.
3. O handler normaliza o numero do cartao e identifica a bandeira pelo prefixo.
4. O handler valida o comprimento aceito para a bandeira detectada.
5. O handler executa o algoritmo de Luhn.
6. Em caso de sucesso, cria o registro mascarado e persiste no banco.
7. Ainda dentro da mesma unidade de trabalho, publica `CardRegisteredIntegrationEvent`.
8. O outbox garante que a mensagem so seja entregue se a transacao for persistida com sucesso.
9. O consumer recebe o evento no `RabbitMQ`.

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

### Falhas

- `400 Bad Request`: dados da requisicao invalidos, como nome insuficiente, data futura ou caracteres indevidos.
- `422 Unprocessable Entity`: cartao bem formado, mas invalido por bandeira, comprimento ou Luhn.

## Persistencia

Tabela principal: `RegisteredCards`

Campos armazenados:

- `Id`
- `Brand`
- `Bin`
- `Last4`
- `Length`
- `CardholderName`
- `BirthDate`
- `CreatedAtUtc`

### Decisao de seguranca

O PAN completo nao e salvo. Isso nao foi pedido explicitamente pelo desafio, mas e uma escolha tecnica importante para demonstrar maturidade. A API ainda valida completamente o numero recebido, mas persiste apenas o necessario para rastreabilidade e auditoria basica.

## Mensageria

Evento publicado:

```json
{
  "cardId": "guid",
  "brand": "VISA",
  "bin": "411111",
  "last4": "1111",
  "cardholderName": "Maria de Souza",
  "occurredAtUtc": "2026-03-13T12:00:00Z"
}
```

### Consistencia

Foi utilizado `MassTransit` com `Entity Framework Outbox`. Isso evita o problema classico de gravar no banco e falhar ao publicar, ou publicar com sucesso sem persistir o registro.

## Testes automatizados

### Dominio

- Validacao dos cartoes obrigatorios do desafio.
- Cartao desconhecido.
- Numero com caracteres invalidos.
- Numero com espacos e hifens.
- Comprimento invalido para bandeira conhecida.

### Aplicacao

- Handler persiste e publica quando o cartao e valido.
- Handler nao persiste nem publica quando o cartao e invalido.
- Validator rejeita data futura e caracteres indevidos.

### Integracao

- `POST /api/cards` retorna `201`, persiste e leva o evento ao consumer.
- `POST /api/cards` retorna `400` em falha de validacao de entrada.
- `POST /api/cards` retorna `422` em falha de negocio do cartao.

## Docker

O `docker-compose.yml` sobe:

- `api`
- `consumer`
- `sqlserver`
- `rabbitmq`

As images da API e do consumer usam build multi-stage com `.NET 8`.

## Troubleshooting

### API sobe antes do SQL Server

A API aplica migration com retry. Mesmo assim, o `docker-compose` tambem usa `healthcheck` para reduzir esse risco.

### Testes de integracao

Os testes de integracao usam `SQLite in-memory` e `MassTransit InMemory` para serem rapidos, deterministas e independentes de infraestrutura externa. A integracao real com `SQL Server` e `RabbitMQ` fica coberta pela configuracao de runtime e pelo fluxo via Docker Compose.

### Erros de restore/build

A solucao esta configurada com:

- `Nullable` habilitado
- analyzers ativos
- warnings tratados como erro

Isso foi mantido propositalmente para segurar a qualidade do codigo.

## Observacoes finais

- O escopo foi mantido enxuto para respeitar o desafio.
- Nao foram adicionados endpoints extras, autenticacao, UI ou outras features que nao aumentariam a avaliacao tecnica.
- O foco foi clareza, consistencia transacional, testabilidade e codigo sem ruido.
