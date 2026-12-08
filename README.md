# DevAgent — MAF na prática v2 (.NET 10)

> **Episódio atual:** `t1-e01` — *O que é um Agente em .NET 10 com MAF (e por que não é só um prompt num `if`)*  
> **Navegação por tag:** `git checkout t1-e01`

Repositório oficial da série **MAF na prática v2** (Canal e Blog **Azure Brasil**): um único agente em **C# / .NET 10** evoluindo peça por peça sobre os primitivos nativos do **Microsoft Agent Framework (`Microsoft.Agents.AI`)**.

## Modelo Mental da Série

```mermaid
flowchart TD
    A["RunAsync(mensagem, session)"] --> B["Middleware (OpenTelemetry / auditoria)"]
    B --> C["AIContextProvider.InvokingAsync"]
    C --> D["IChatClient + ChatClientAgent (Ep. 1)"]
    D --> E["AIContextProvider.InvokedAsync"]
    E --> F["Resposta ao chamador"]
```

## Como rodar (escolha o provedor sem alterar o agente)

### 1. GitHub Models (padrão)
```bash
export GITHUB_TOKEN="seu-token"
dotnet run --project src/DevAgent -- "Explique em 3 linhas a diferenca entre record e class em C#."
```

### 2. OpenAI
```bash
export DEVAGENT_PROVIDER=openai
export OPENAI_API_KEY="sua-chave"
export DEVAGENT_MODEL=gpt-4o-mini
dotnet run --project src/DevAgent -- "Explique IChatClient em .NET."
```

### 3. Azure OpenAI / Microsoft Foundry
```bash
export DEVAGENT_PROVIDER=azure-openai
export AZURE_OPENAI_ENDPOINT="https://seu-recurso.openai.azure.com"
export AZURE_OPENAI_DEPLOYMENT="seu-deployment"
export AZURE_OPENAI_API_KEY="sua-chave" # opcional se usar az login / DefaultAzureCredential
dotnet run --project src/DevAgent -- "Explique IChatClient em .NET."
```

### 4. Ollama local (custo zero)
```bash
export DEVAGENT_PROVIDER=ollama
export DEVAGENT_MODEL=qwen2.5-coder
dotnet run --project src/DevAgent -- "Explique IChatClient em .NET."
```

## Rodando os testes (ZERO tokens / 100% offline)

```bash
dotnet test DevAgent.slnx
```

## O que revisar se uma IA gerou isso para você (`t1-e01`)
1. O código do agente depende apenas de `IChatClient` (sem `OpenAIClient` ou `AzureOpenAIClient` vazando para dentro do agente)?
2. As credenciais são validadas *fail-fast* na inicialização, sem chaves hardcoded?
3. Existe teste unitário determinístico com `IChatClient` fake validando que `Instructions` e mensagem chegam corretamente sem gastar tokens?
