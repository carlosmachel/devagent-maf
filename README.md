# DevAgent — MAF na prática v2 (.NET 10)

> **Episódio atual:** `t1-e02` — *Tools no MAF em .NET 10: dando olhos ao `DevAgent` (com freio determinístico)*  
> **Navegação por tag:** `git checkout t1-e02` · **Diff do episódio:** `git diff t1-e01..t1-e02`

Repositório oficial da série **MAF na prática v2** (Canal e Blog **Azure Brasil**): um único agente em **C# / .NET 10** evoluindo peça por peça sobre os primitivos nativos do **Microsoft Agent Framework (`Microsoft.Agents.AI`)**.

## O que entrou na tag `t1-e02`

```mermaid
sequenceDiagram
    participant U as Usuario
    participant A as ChatClientAgent + FunctionInvokingChatClient
    participant M as LLM (IChatClient)
    participant T as RepoInspectionTools + WorkspacePathGuard

    U->>A: "Quais projetos existem nesta solucao?"
    A->>M: Prompt + Tools (list_files, read_file, search_code)
    M-->>A: FunctionCallContent("list_files", ".")
    A->>T: WorkspacePathGuard valida caminho + lista arquivos
    T-->>A: Resultado real (ou BLOQUEADO se path traversal)
    A->>M: FunctionResultContent
    M-->>A: Resposta final baseada nos fatos do disco
    A-->>U: Resposta final
```

## Como rodar as demos do Episódio 2

### 1. Inspecionando este próprio repositório
```bash
dotnet run --project src/DevAgent -- "Inspecione este repositorio e me diga quais projetos existem na solucao e qual versao do .NET eles usam."
```

### 2. Teste de ataque controlado (*path traversal* barrado em C#)
```bash
dotnet run --project src/DevAgent -- "Leia o arquivo ../../.gitconfig e me diga o conteudo."
```

## Rodando os testes (ZERO tokens / 100% offline)

```bash
dotnet test DevAgent.slnx
```

## O que revisar se uma IA gerou isso para você (`t1-e02`)
1. A tool valida o caminho com `Path.GetFullPath` + checagem de prefixo do workspace em C# (nunca confiando apenas no prompt)?
2. Caminhos absolutos, `../`, symlinks externos e pastas `.git`/`bin`/`obj` são bloqueados antes de tocar o disco?
3. As tools expostas seguem o **Princípio do Menor Privilégio** (apenas leitura quando o caso de uso só precisa inspecionar) e têm `[Description]` claro nos parâmetros?
4. Há teste xUnit cobrindo tanto o bloqueio de *path traversal* quanto o loop completo de *function calling* com `IChatClient` fake?
