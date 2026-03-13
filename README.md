# Credit Card Verifier

API REST em `.NET 8` para validar cartoes de credito, identificar bandeira, aplicar algoritmo de Luhn, persistir o cadastro no `SQL Server` e publicar um evento no `RabbitMQ` com `MassTransit`.

Este projeto foi construído para atender o desafio tecnico com foco em qualidade de implementacao, clareza arquitetural, testabilidade e consistencia operacional.

## Objetivo da solucao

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
6. emissao de evento de integracao apos sucesso.

## Decisoes tecnicas

### 1. Arquitetura em Vertical Slice

A solucao foi separada em:

- `CreditCardVerifier.Api`
- `CreditCardVerifier.Application`
- `CreditCardVerifier.Domain`
- `CreditCardVerifier.Infrastructure`
- `CreditCardVerifier.Consumer`

Essa escolha entrega separacao clara de responsabilidades sem adicionar o excesso de camadas e boilerplate de uma Clean Architecture mais pesada para um desafio desse porte.

### 2. MediatR para o caso de uso principal

O cadastro do cartao foi implementado como `RegisterCardCommand`, o que deixa o fluxo explicito, coeso e facil de testar.

### 3. FluentValidation para validacao de entrada

As regras de payload ficaram centralizadas em validator dedicado e executadas no pipeline de aplicacao, evitando validacao espalhada em controller e handler.

### 4. Regra de cartao implementada manualmente

A identificacao da bandeira e o algoritmo de Luhn foram implementados sem bibliotecas de terceiros, conforme o enunciado.

### 5. Persistencia sem armazenar o PAN completo

Mesmo o desafio nao exigindo explicitamente esse cuidado, a solucao nao persiste o numero completo do cartao. Sao armazenados:

- `Brand`
- `Bin`
- `Last4`
- `Length`
- `CardholderName`
- `BirthDate`
- `CreatedAtUtc`

Isso demonstra maturidade tecnica e reduz risco desnecessario de exposicao de dado sensivel.

### 6. Outbox para consistencia entre banco e evento

Foi usado `MassTransit` com `Entity Framework Outbox` para evitar cenarios inconsistentes como:

- gravar no banco e falhar ao publicar;
- publicar a mensagem e falhar antes de persistir.

### 7. Testes por camada

Os testes foram separados em:

- dominio: regra pura de cartao;
- aplicacao: handler e validator;
- integracao: endpoint HTTP, persistencia e consumo de evento.

Essa divisao dá cobertura real sem depender apenas de teste de ponta a ponta.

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

### Endpoint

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

Status: `201 Created`

```json
{
  "id": "48dbcdd5-af46-48ab-8c4f-151701f7df39",
  "brand": "VISA",
  "maskedCardNumber": "411111******1111",
  "createdAtUtc": "2026-03-13T17:35:55.8476271Z"
}
```

### Respostas de erro

- `400 Bad Request`: payload invalido
- `422 Unprocessable Entity`: cartao com falha de regra de negocio

## Como rodar com Docker

### Pre-requisitos

- Docker com suporte a `docker compose`

### Subida da stack

Na raiz do repositorio:

```bash
docker compose up --build
```

Para subir em background:

```bash
docker compose up --build -d
```

### O que sera iniciado

O `docker-compose.yml` sobe:

- `api`
- `consumer`
- `sqlserver`
- `rabbitmq`

### Portas

- API: `http://localhost:8080`
- Swagger: `http://localhost:8080/swagger`
- RabbitMQ Management: `http://localhost:15672`
- SQL Server: `localhost,1433`

Credenciais padrao do RabbitMQ:

- usuario: `guest`
- senha: `guest`

Credenciais padrao do SQL Server:

- usuario: `sa`
- senha: `Your_password123`

### Como verificar se a stack subiu corretamente

```bash
docker compose ps
```

O esperado e ver:

- `sqlserver` saudável
- `rabbitmq` saudável
- `api` em execucao
- `consumer` em execucao

### Teste manual da API apos subir

```bash
curl --request POST "http://localhost:8080/api/cards" \
  --header "Content-Type: application/json" \
  --data "{\"cardNumber\":\"4111111111111111\",\"cardholderName\":\"Maria de Souza\",\"birthDate\":\"1990-05-20\"}"
```

### Como parar a stack

```bash
docker compose down
```

Para remover tambem os volumes:

```bash
docker compose down -v
```

## Como rodar localmente sem Docker

Se preferir rodar os processos manualmente:

1. Suba um `SQL Server`.
2. Suba um `RabbitMQ`.
3. Ajuste as configuracoes em:
   - `src/CreditCardVerifier.Api/appsettings.json`
   - `src/CreditCardVerifier.Consumer/appsettings.json`
4. Execute:

```bash
dotnet restore
dotnet test
dotnet run --project src/CreditCardVerifier.Api
dotnet run --project src/CreditCardVerifier.Consumer
```

## Banco de dados

Tabela principal: `RegisteredCards`

Campos persistidos:

- `Id`
- `Brand`
- `Bin`
- `Last4`
- `Length`
- `CardholderName`
- `BirthDate`
- `CreatedAtUtc`

As migrations ficam em:

- `src/CreditCardVerifier.Infrastructure/Persistence/Migrations`

A API aplica migration automaticamente ao subir.

## Evento publicado

Quando o cadastro e bem-sucedido, a aplicacao publica `CardRegisteredIntegrationEvent` com:

- `CardId`
- `Brand`
- `Bin`
- `Last4`
- `CardholderName`
- `OccurredAtUtc`

O `consumer` da solucao consome esse evento e registra o processamento em log.

## Testes automatizados

### Execucao

```bash
dotnet test
```

### Cobertura principal

- Cartoes exigidos no enunciado.
- Casos de borda de formato, bandeira, comprimento e checksum.
- Garantia de que handler so persiste e publica em caso de sucesso.
- Teste do endpoint com respostas `201`, `400` e `422`.

## Validacao final realizada

Validacoes executadas nesta entrega:

- `dotnet build CreditCardVerifier.sln`
- `dotnet test CreditCardVerifier.sln`
- subida via `docker compose` em WSL
- chamada real ao endpoint retornando `201`
- confirmacao de registro no `SQL Server`
- confirmacao de consumo do evento no `consumer`

## Troubleshooting

### API nao responde apos `docker compose up`

Verifique:

```bash
docker compose ps
docker compose logs api
docker compose logs sqlserver
docker compose logs rabbitmq
```

### Consumer nao consome de imediato

Pode haver uma tentativa inicial de conexao antes do RabbitMQ ficar pronto. A reconexao ocorre automaticamente e o barramento sobe em seguida.

### Porta ocupada

Se `8080`, `1433`, `5672` ou `15672` estiverem ocupadas, ajuste o mapeamento no [docker-compose.yml](C:/Users/joao.cardoso/GitHub/TesteSEB/docker-compose.yml).

## Arquivos importantes

- [Program.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Api/Program.cs)
- [RegisterCardCommandHandler.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Application/Features/Cards/RegisterCard/RegisterCardCommandHandler.cs)
- [CreditCardNumberValidator.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Domain/Cards/CreditCardNumberValidator.cs)
- [DependencyInjection.cs](C:/Users/joao.cardoso/GitHub/TesteSEB/src/CreditCardVerifier.Infrastructure/DependencyInjection.cs)
- [docker-compose.yml](C:/Users/joao.cardoso/GitHub/TesteSEB/docker-compose.yml)

## Documentacao complementar

O detalhamento expandido da arquitetura, fluxo, mensageria e troubleshooting continua em [DOCUMENTACAO_COMPLETA.md](C:/Users/joao.cardoso/GitHub/TesteSEB/DOCUMENTACAO_COMPLETA.md).
