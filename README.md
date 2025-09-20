E-Commerce Microservices

Projeto de microserviços em .NET 9/8 para gestão de estoque e vendas, com comunicação síncrona e assíncrona, usando RabbitMQ, SQL Server e API Gateway.

📦 Arquitetura

StockService: API REST + EF Core para gerenciar produtos e estoque.

Consome eventos OrderCreated do RabbitMQ para decrementar estoque.

SalesService: API REST + EF Core para pedidos.

Valida estoque via StockService (HTTP) e publica OrderCreated no RabbitMQ.

ApiGateway: Ocelot (ou YARP) para roteamento e validação de JWT.

RabbitMQ: Broker para comunicação assíncrona (eventos).

AuthService: Emite JWT para autenticação dos usuários.

⚙️ Pré-requisitos

.NET SDK 8 ou 9 (dotnet --version)

Visual Studio / VS Code + C# extension

Docker + Docker Compose (para RabbitMQ + SQL Server)

dotnet-ef para migrations (dotnet tool install --global dotnet-ef)

🏗️ Estrutura do projeto
ecommerce-microservices/
├── StockService/
├── SalesService/
├── ApiGateway/
├── AuthService/
└── docker-compose.yml

🔧 Pacotes principais

StockService

EF Core (SQL Server, Design, Tools)

RabbitMQ.Client

JwtBearer

Swashbuckle (Swagger)

SalesService

EF Core

RabbitMQ.Client

JwtBearer

Polly (retry/circuit-breaker)

Swashbuckle

ApiGateway

Ocelot

JwtBearer

AuthService

JwtBearer

System.IdentityModel.Tokens.Jwt

🗄️ Banco de dados e migrations

Exemplo StockService DbContext:

public class StockDbContext : DbContext {
    public DbSet<Product> Products { get; set; } = null!;
}


Criar migrations:

dotnet ef migrations add InitialCreate --project StockService --startup-project StockService
dotnet ef database update --project StockService --startup-project StockService

🔁 Fluxo de pedidos

Cliente envia pedido → SalesService (POST /api/orders).

SalesService valida estoque via HTTP StockService.

Pedido válido → salva no DB + publica evento OrderCreated no RabbitMQ.

StockService consome evento → decrementa estoque.

🔐 Autenticação JWT

AuthService gera JWT (POST /auth/login).

ApiGateway e APIs protegem endpoints via [Authorize].

🌐 API Gateway (Ocelot)

ocelot.json exemplo:

{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/products/{everything}",
      "DownstreamHostAndPorts": [ { "Host": "stockservice", "Port": 80 } ],
      "UpstreamPathTemplate": "/stock/{everything}",
      "AuthenticationOptions": { "AuthenticationProviderKey": "JwtBearer" }
    }
  ],
  "GlobalConfiguration": { "BaseUrl": "http://localhost:5000" }
}

🐳 Docker Compose
version: '3.8'
services:
  rabbitmq:
    image: rabbitmq:3-management
    ports: ["5672:5672", "15672:15672"]
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2019-latest
    environment:
      SA_PASSWORD: "Your_password123"
      ACCEPT_EULA: "Y"
    ports: ["1433:1433"]
  stockservice:
    build: ./StockService
    depends_on: [sqlserver, rabbitmq]
  salesservice:
    build: ./SalesService
    depends_on: [rabbitmq, stockservice]
  apigateway:
    build: ./ApiGateway
    ports: ["5000:80"]
    depends_on: [stockservice, salesservice]

🚀 Testando localmente

Subir infra: docker-compose up --build

Obter JWT: POST http://localhost:5000/auth/login

Criar produto: POST /stock/api/products

Criar pedido: POST /sales/api/orders

Verificar estoque: GET /stock/api/products/{id}

✅ Boas práticas

Resiliência: Polly para retries/circuit-breaker.

Idempotência: garantir que mensagens RabbitMQ não causem duplicação.

Observabilidade: logs, tracing e health checks.

Segurança: JWT ou provedor de identidade externo em produção.

📚 Referências

.NET

RabbitMQ .NET Client

EF Core

JWT Authentication

Ocelot API Gateway