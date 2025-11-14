# 🚀 Guia Rápido de Execução

## Opção 1: Executar com Docker (Recomendado)

### Pré-requisitos
- Docker Desktop instalado e rodando

### Passos

1. **Abra o terminal na pasta do projeto:**
   ```powershell
   cd C:\Users\Luana\OneDrive\Documentos\GitHub\TaskManagement
   ```

2. **Execute o docker-compose:**
   ```powershell
   docker-compose up --build
   ```

3. **Aguarde os containers iniciarem** (pode levar alguns minutos na primeira vez)

4. **Acesse a API:**
   - Swagger UI: http://localhost:5000/swagger
   - API Base: http://localhost:5000/api

### Parar os containers:
```powershell
docker-compose down
```

---

## Opção 2: Executar Localmente (sem Docker)

### Pré-requisitos
- .NET 8.0 SDK instalado
- **NÃO precisa de SQL Server!** O projeto usa SQLite em desenvolvimento local

### Passos

1. **Verifique se o .NET está instalado:**
   ```powershell
   dotnet --version
   ```
   Deve mostrar: 8.0.x ou superior

2. **Restaure as dependências:**
   ```powershell
   dotnet restore
   ```

3. **Execute a API:**
   ```powershell
   cd TaskManagement.API
   dotnet run
   ```
   
   O projeto irá:
   - Criar automaticamente um banco SQLite (`TaskManagement.db`) na pasta do projeto
   - Criar as tabelas automaticamente
   - Popular com dados iniciais (usuários de teste)

4. **Acesse a API:**
   - Swagger UI: http://localhost:5000/swagger ou https://localhost:5001/swagger
   - API Base: http://localhost:5000/api

### Usando SQL Server Localmente (Opcional)

Se você preferir usar SQL Server localmente ao invés de SQLite:

1. **Instale o SQL Server** (ou SQL Server Express)
2. **Configure a connection string** no arquivo `TaskManagement.API/appsettings.Development.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=localhost;Database=TaskManagementDb;User Id=sa;Password=SuaSenha;TrustServerCertificate=True;"
   }
   ```
3. Execute normalmente com `dotnet run`

---

## Opção 3: Executar os Testes

```powershell
cd TaskManagement.Tests
dotnet test
```

Para ver cobertura de testes:
```powershell
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

---

## 📝 Exemplos de Uso da API

### 1. Criar um Projeto
```powershell
Invoke-RestMethod -Uri "http://localhost:5000/api/Projects" -Method POST -ContentType "application/json" -Body '{"name":"Meu Projeto","description":"Descrição","userId":1}'
```

### 2. Listar Projetos do Usuário
```powershell
Invoke-RestMethod -Uri "http://localhost:5000/api/Projects/user/1" -Method GET
```

### 3. Criar uma Tarefa
```powershell
$body = @{
    title = "Nova Tarefa"
    description = "Descrição da tarefa"
    dueDate = "2024-12-31T23:59:59Z"
    priority = 1
    projectId = 1
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:5000/api/Tasks?userId=1" -Method POST -ContentType "application/json" -Body $body
```

### 4. Listar Tarefas de um Projeto
```powershell
Invoke-RestMethod -Uri "http://localhost:5000/api/Tasks/project/1/user/1" -Method GET
```

### 5. Atualizar Status de uma Tarefa
```powershell
$body = @{
    status = 2
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:5000/api/Tasks/1/user/1" -Method PUT -ContentType "application/json" -Body $body
```

---

## ⚠️ Problemas Comuns

### Erro de conexão com banco de dados
- Verifique se o SQL Server está rodando
- Confirme a connection string em `appsettings.json`
- No Docker, aguarde o SQL Server estar saudável (healthcheck)

### Porta já em uso
- Altere a porta no `docker-compose.yml` ou `launchSettings.json`
- Ou pare o processo que está usando a porta

### Erro ao compilar
- Execute `dotnet restore` novamente
- Verifique se tem o .NET 8.0 SDK instalado

---

## 📚 Mais Informações

Consulte o [README.md](README.md) para informações detalhadas sobre o projeto.

