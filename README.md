# Task Management API

Sistema de gerenciamento de tarefas desenvolvido em .NET 8.0 (C#) que permite aos usuários organizar e monitorar suas tarefas diárias, bem como colaborar com colegas de equipe.

## 📋 Funcionalidades

### Fase 1: API Coding

A API RESTful implementa as seguintes funcionalidades:

1. **Listagem de Projetos** - Listar todos os projetos do usuário
2. **Visualização de Tarefas** - Visualizar todas as tarefas de um projeto específico
3. **Criação de Projetos** - Criar um novo projeto
4. **Criação de Tarefas** - Adicionar uma nova tarefa a um projeto
5. **Atualização de Tarefas** - Atualizar o status ou detalhes de uma tarefa
6. **Remoção de Tarefas** - Remover uma tarefa de um projeto

### Regras de Negócio Implementadas

1. **Prioridades de Tarefas:**
   - Cada tarefa possui uma prioridade (baixa, média, alta)
   - A prioridade não pode ser alterada após a criação da tarefa

2. **Restrições de Remoção de Projetos:**
   - Um projeto não pode ser removido se houver tarefas pendentes
   - A API retorna erro sugerindo a conclusão ou remoção das tarefas primeiro

3. **Histórico de Atualizações:**
   - Todas as alterações em tarefas são registradas no histórico
   - O histórico inclui campo alterado, valores antigo/novo, data e usuário

4. **Limite de Tarefas por Projeto:**
   - Cada projeto tem limite máximo de 20 tarefas
   - Tentar adicionar mais tarefas resulta em erro

5. **Relatórios de Desempenho:**
   - Endpoint para gerar relatórios de desempenho
   - Apenas usuários com função "Manager" podem acessar
   - Calcula número médio de tarefas concluídas por usuário nos últimos 30 dias

6. **Comentários nas Tarefas:**
   - Usuários podem adicionar comentários às tarefas
   - Comentários são registrados no histórico de alterações

## 🛠️ Tecnologias Utilizadas

- **.NET 8.0** - Framework principal
- **ASP.NET Core Web API** - Framework para construção da API
- **Entity Framework Core 8.0** - ORM para acesso a dados
- **SQL Server** - Banco de dados
- **AutoMapper** - Mapeamento de objetos
- **xUnit** - Framework de testes
- **FluentAssertions** - Assertions mais legíveis nos testes
- **Moq** - Mocking para testes
- **Docker** - Containerização da aplicação

## 📁 Estrutura do Projeto

```
TaskManagement/
├── TaskManagement.API/          # Projeto principal da API
│   ├── Controllers/             # Controllers da API
│   ├── Data/                    # DbContext e configurações de banco
│   ├── DTOs/                    # Data Transfer Objects
│   ├── Mapping/                 # Perfis do AutoMapper
│   ├── Models/                  # Entidades do domínio
│   └── Services/                # Lógica de negócio
├── TaskManagement.Tests/        # Projeto de testes unitários
│   ├── Helpers/                 # Helpers para testes
│   └── Services/                # Testes dos serviços
├── Dockerfile                   # Configuração Docker da API
├── docker-compose.yml           # Orquestração dos containers
└── README.md                    # Este arquivo
```

## 🚀 Como Executar

### Pré-requisitos

- Docker e Docker Compose instalados
- Git (opcional, para clonar o repositório)

### Executando com Docker

1. **Clone o repositório** (ou navegue até a pasta do projeto):
   ```bash
   git clone <url-do-repositorio>
   cd TaskManagement
   ```

2. **Execute o docker-compose**:
   ```bash
   docker-compose up --build
   ```

   Este comando irá:
   - Construir a imagem da API
   - Iniciar o container do SQL Server
   - Iniciar o container da API
   - Aguardar o SQL Server estar saudável antes de iniciar a API

3. **Acesse a API**:
   - API: `http://localhost:5000`
   - Swagger UI: `http://localhost:5000/swagger`

### Executando Localmente (sem Docker)

1. **Instale o .NET 8.0 SDK**:
   - Download: https://dotnet.microsoft.com/download/dotnet/8.0

2. **Configure o SQL Server**:
   - Instale o SQL Server ou use SQL Server Express
   - Atualize a connection string em `appsettings.json`

3. **Restaure as dependências**:
   ```bash
   dotnet restore
   ```

4. **Execute as migrações** (se necessário):
   ```bash
   cd TaskManagement.API
   dotnet ef database update
   ```

5. **Execute a API**:
   ```bash
   dotnet run
   ```

6. **Acesse a API**:
   - API: `http://localhost:5000` ou `https://localhost:5001`
   - Swagger UI: `http://localhost:5000/swagger` ou `https://localhost:5001/swagger`

### Executando os Testes

```bash
cd TaskManagement.Tests
dotnet test
```

Para ver a cobertura de testes:
```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

## 📚 Endpoints da API

### Projetos

- `GET /api/Projects/user/{userId}` - Lista todos os projetos do usuário
- `GET /api/Projects/{id}/user/{userId}` - Obtém um projeto específico
- `POST /api/Projects` - Cria um novo projeto
- `DELETE /api/Projects/{id}/user/{userId}` - Remove um projeto

### Tarefas

- `GET /api/Tasks/project/{projectId}/user/{userId}` - Lista tarefas de um projeto
- `GET /api/Tasks/{id}/user/{userId}` - Obtém uma tarefa específica
- `POST /api/Tasks?userId={userId}` - Cria uma nova tarefa
- `PUT /api/Tasks/{id}/user/{userId}` - Atualiza uma tarefa
- `DELETE /api/Tasks/{id}/user/{userId}` - Remove uma tarefa
- `POST /api/Tasks/comments?userId={userId}` - Adiciona um comentário a uma tarefa

### Relatórios

- `GET /api/Reports/performance/user/{userId}` - Gera relatório de desempenho (apenas Managers)

## 📝 Exemplos de Uso

### Criar um Projeto

```bash
curl -X POST "http://localhost:5000/api/Projects" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Meu Projeto",
    "description": "Descrição do projeto",
    "userId": 1
  }'
```

### Criar uma Tarefa

```bash
curl -X POST "http://localhost:5000/api/Tasks?userId=1" \
  -H "Content-Type: application/json" \
  -d '{
    "title": "Nova Tarefa",
    "description": "Descrição da tarefa",
    "dueDate": "2024-12-31T23:59:59Z",
    "priority": 1,
    "projectId": 1
  }'
```

### Atualizar Status de uma Tarefa

```bash
curl -X PUT "http://localhost:5000/api/Tasks/1/user/1" \
  -H "Content-Type: application/json" \
  -d '{
    "status": 2
  }'
```

## 🧪 Testes

O projeto possui testes unitários com cobertura superior a 80%, testando:

- Criação, listagem e remoção de projetos
- Criação, atualização e remoção de tarefas
- Validação de regras de negócio (limite de tarefas, remoção de projetos com tarefas pendentes)
- Histórico de alterações
- Comentários em tarefas
- Relatórios de desempenho (acesso restrito)

## 📊 Banco de Dados

O banco de dados utiliza as seguintes entidades:

- **User**: Usuários do sistema
- **Project**: Projetos criados pelos usuários
- **Task**: Tarefas dentro dos projetos
- **TaskHistory**: Histórico de alterações das tarefas
- **Comment**: Comentários nas tarefas

## 🔐 Autenticação

**Nota**: A autenticação não foi implementada nesta fase, conforme especificado. O `userId` é passado como parâmetro nas requisições. Em produção, isso seria gerenciado por um serviço de autenticação externo.

## 📈 Fase 2: Refinamento

### Perguntas para o Product Owner (PO)

Para o refinamento e futuras implementações, as seguintes perguntas seriam importantes:

1. **Autenticação e Autorização:**
   - Qual sistema de autenticação será utilizado? (JWT, OAuth2, Identity Server, etc.)
   - Como será feita a integração com o serviço de autenticação externo?
   - Quais são os requisitos de segurança e políticas de senha?

2. **Colaboração em Equipe:**
   - Como será implementada a colaboração entre usuários? (compartilhamento de projetos, atribuição de tarefas a outros usuários)
   - Haverá notificações quando tarefas forem atribuídas ou atualizadas?
   - Como será o controle de permissões? (leitura, escrita, administração)

3. **Funcionalidades Adicionais:**
   - Será necessário suporte para anexos/arquivos nas tarefas?
   - Haverá sistema de tags/categorias para organizar tarefas?
   - Será necessário suporte para subtarefas?
   - Haverá integração com calendários externos?

4. **Performance e Escalabilidade:**
   - Qual é o volume esperado de usuários e tarefas?
   - Será necessário cache? Qual estratégia?
   - Haverá necessidade de busca avançada/filtros complexos?
   - Será necessário suporte para paginação em listagens grandes?

5. **Relatórios e Analytics:**
   - Quais outros tipos de relatórios serão necessários?
   - Haverá necessidade de exportação de dados (PDF, Excel, CSV)?
   - Será necessário dashboard com gráficos e métricas?

6. **UX/UI:**
   - Haverá aplicativo mobile? (iOS, Android)
   - Será necessário suporte para notificações push?
   - Haverá integração com email para notificações?

7. **Integrações:**
   - Será necessário integração com outras ferramentas? (Slack, Teams, Jira, etc.)
   - Haverá API pública para integrações de terceiros?

8. **Regras de Negócio:**
   - O limite de 20 tarefas por projeto é fixo ou configurável por projeto/usuário?
   - Haverá templates de projetos/tarefas?
   - Será necessário workflow customizável para status de tarefas?

9. **Auditoria e Compliance:**
   - Quais dados precisam ser auditados além do histórico de tarefas?
   - Haverá necessidade de LGPD/GDPR compliance?
   - Qual é o período de retenção de dados?

10. **Deploy e Infraestrutura:**
    - Qual ambiente de produção será utilizado? (Azure, AWS, on-premise)
    - Haverá necessidade de CI/CD?
    - Qual é a estratégia de backup e disaster recovery?

## 🚀 Fase 3: Melhorias Futuras

### Arquitetura e Padrões

1. **Clean Architecture:**
   - Separar em camadas: Domain, Application, Infrastructure, Presentation
   - Implementar Domain-Driven Design (DDD) para melhor modelagem do domínio
   - Usar CQRS (Command Query Responsibility Segregation) para separar leitura e escrita

2. **Repository Pattern:**
   - Implementar padrão Repository para abstrair acesso a dados
   - Facilitar testes e troca de implementação de banco de dados

3. **Mediator Pattern:**
   - Usar MediatR para desacoplar controllers dos serviços
   - Implementar handlers para cada operação (CreateProjectCommand, UpdateTaskCommand, etc.)

4. **Specification Pattern:**
   - Para queries complexas e reutilizáveis
   - Facilitar composição de filtros

### Performance e Otimização

1. **Cache:**
   - Implementar Redis para cache de consultas frequentes
   - Cache de projetos e tarefas do usuário
   - Cache de relatórios com TTL apropriado

2. **Paginação:**
   - Implementar paginação em todas as listagens
   - Usar cursor-based pagination para grandes volumes

3. **Índices no Banco de Dados:**
   - Adicionar índices em campos frequentemente consultados (UserId, ProjectId, Status, DueDate)
   - Otimizar queries com Include() seletivo

4. **Async/Await:**
   - Garantir que todas as operações I/O sejam assíncronas
   - Usar IAsyncEnumerable para streaming de grandes volumes

### Segurança

1. **Autenticação e Autorização:**
   - Implementar JWT Bearer Authentication
   - Usar Identity Framework ou integração com serviço externo
   - Implementar Role-Based Access Control (RBAC)

2. **Validação:**
   - Usar FluentValidation para validações complexas
   - Validar DTOs antes de processar

3. **Rate Limiting:**
   - Implementar rate limiting para prevenir abuso
   - Diferentes limites para diferentes endpoints

4. **HTTPS e Segurança de Dados:**
   - Forçar HTTPS em produção
   - Criptografar dados sensíveis no banco
   - Implementar sanitização de inputs

### Observabilidade

1. **Logging:**
   - Implementar logging estruturado (Serilog)
   - Níveis apropriados (Debug, Info, Warning, Error)
   - Logging de operações críticas

2. **Métricas:**
   - Implementar Application Insights ou Prometheus
   - Métricas de performance, erros, uso de recursos

3. **Tracing:**
   - Implementar distributed tracing (OpenTelemetry)
   - Correlação de requisições

4. **Health Checks:**
   - Implementar health checks para API e banco de dados
   - Endpoint `/health` para monitoramento

### Testes

1. **Testes de Integração:**
   - Adicionar testes de integração para validar fluxos completos
   - Testes de API usando TestServer

2. **Testes de Performance:**
   - Implementar testes de carga (k6, JMeter)
   - Identificar gargalos

3. **Testes E2E:**
   - Testes end-to-end para cenários críticos

### Cloud e DevOps

1. **Containerização:**
   - Otimizar Dockerfile (multi-stage builds)
   - Usar .NET 8.0 runtime image para produção

2. **Orquestração:**
   - Kubernetes para orquestração em produção
   - Helm charts para deployment

3. **CI/CD:**
   - Pipeline CI/CD (GitHub Actions, Azure DevOps, GitLab CI)
   - Testes automatizados no pipeline
   - Deploy automatizado em ambientes

4. **Infraestrutura como Código:**
   - Terraform ou Bicep para provisionamento
   - Azure Resource Manager ou AWS CloudFormation

5. **Monitoramento em Produção:**
   - Application Insights, DataDog, ou New Relic
   - Alertas configurados

### Banco de Dados

1. **Migrations:**
   - Usar EF Core Migrations para versionamento do schema
   - Scripts de migração versionados

2. **Read Replicas:**
   - Implementar read replicas para escalar leituras
   - Separar queries de leitura e escrita

3. **Backup e Recovery:**
   - Estratégia de backup automatizado
   - Testes de restore periódicos

### API Design

1. **Versionamento:**
   - Implementar versionamento de API (v1, v2)
   - Manter compatibilidade retroativa

2. **Documentação:**
   - Swagger/OpenAPI completo com exemplos
   - Documentação de erros e códigos de status

3. **HATEOAS:**
   - Considerar HATEOAS para navegação de recursos
   - Links relacionados nas respostas

### Qualidade de Código

1. **Code Analysis:**
   - Configurar SonarQube ou similar
   - Regras de qualidade de código

2. **Refatoração:**
   - Extrair constantes mágicas
   - Reduzir complexidade ciclomática
   - Aplicar SOLID principles consistentemente

3. **Documentação:**
   - XML comments em métodos públicos
   - README detalhado
   - Arquitetura decision records (ADRs)

## 📄 Licença

Este projeto foi desenvolvido como parte de um desafio técnico.

## 👥 Contribuindo

Este é um projeto de demonstração. Para sugestões ou melhorias, abra uma issue ou pull request.

