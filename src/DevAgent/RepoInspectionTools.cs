using System.ComponentModel;
using System.Globalization;
using System.IO.Enumeration;
using System.Text;
using Microsoft.Extensions.AI;

namespace DevAgent;

/// <summary>
/// Tools somente-leitura do DevAgent (Principio do Menor Privilegio).
/// Toda validacao de caminho passa pelo WorkspacePathGuard antes de tocar o disco.
/// </summary>
public sealed class RepoInspectionTools
{
    private const int MaxListEntries = 100;
    private const int MaxReadLines = 200;
    private const int MaxSearchMatches = 30;

    private readonly WorkspacePathGuard _guard;
    private readonly Action<string>? _onToolCall;

    public RepoInspectionTools(WorkspacePathGuard guard, Action<string>? onToolCall = null)
    {
        _guard = guard ?? throw new ArgumentNullException(nameof(guard));
        _onToolCall = onToolCall;
    }

    public IReadOnlyList<AIFunction> CreateTools() =>
    [
        AIFunctionFactory.Create(
            ListFiles,
            name: "list_files",
            description: "Lista arquivos dentro de uma pasta relativa do repositorio (ex.: '.' ou 'src'). Ignora .git, bin e obj."),
        AIFunctionFactory.Create(
            ReadFile,
            name: "read_file",
            description: "Le um arquivo texto relativo ao workspace com linhas numeradas. Aceita startLine (1-based) e maxLines."),
        AIFunctionFactory.Create(
            SearchCode,
            name: "search_code",
            description: "Busca uma string (case-insensitive) nos arquivos texto dentro do repositorio e retorna arquivo, linha e trecho.")
    ];

    public string ListFiles(
        [Description("Diretorio relativo a raiz do workspace. Use '.' para a raiz.")]
        string relativePath = ".",
        [Description("Filtro opcional de nome de arquivo, ex.: '*.cs' ou '*.csproj'.")]
        string? searchPattern = null)
    {
        _onToolCall?.Invoke($"list_files('{relativePath}', pattern='{searchPattern ?? "*"}')");

        try
        {
            var root = _guard.ResolveDirectoryPath(relativePath);
            if (!Directory.Exists(root))
            {
                return $"ERRO: Diretorio '{relativePath}' nao encontrado.";
            }

            var files = new List<string>();
            CollectFiles(root, searchPattern, files);

            if (files.Count == 0)
            {
                return $"Nenhum arquivo encontrado em '{relativePath}'.";
            }

            var truncated = files.Count > MaxListEntries;
            var lines = files.Take(MaxListEntries).ToList();
            if (truncated)
            {
                lines.Add($"... (truncado em {MaxListEntries} arquivos)");
            }

            return string.Join(Environment.NewLine, lines);
        }
        catch (UnauthorizedAccessException ex)
        {
            return $"BLOQUEADO: {ex.Message}";
        }
    }

    public string ReadFile(
        [Description("Caminho do arquivo relativo a raiz do workspace.")]
        string relativePath,
        [Description("Linha inicial 1-based (padrao: 1).")]
        int startLine = 1,
        [Description("Quantidade maxima de linhas para ler (padrao: 120, maximo: 200).")]
        int maxLines = 120)
    {
        _onToolCall?.Invoke($"read_file('{relativePath}', startLine={startLine})");

        if (startLine < 1)
        {
            return "ERRO: startLine deve ser >= 1.";
        }

        try
        {
            var fullPath = _guard.ResolveFilePath(relativePath);
            if (!File.Exists(fullPath))
            {
                return $"ERRO: Arquivo '{relativePath}' nao encontrado.";
            }

            var limit = Math.Clamp(maxLines, 1, MaxReadLines);
            var buffer = new StringBuilder();
            var lineNumber = 0;
            var returned = 0;

            foreach (var line in File.ReadLines(fullPath))
            {
                lineNumber++;
                if (lineNumber < startLine)
                {
                    continue;
                }

                if (returned >= limit)
                {
                    buffer.AppendLine(CultureInfo.InvariantCulture, $"... (truncado apos {limit} linhas; use startLine={lineNumber} para continuar)");
                    break;
                }

                buffer.AppendLine(CultureInfo.InvariantCulture, $"{lineNumber}: {line}");
                returned++;
            }

            return returned == 0
                ? $"Arquivo '{relativePath}' vazio ou startLine alem do fim."
                : buffer.ToString().TrimEnd();
        }
        catch (UnauthorizedAccessException ex)
        {
            return $"BLOQUEADO: {ex.Message}";
        }
    }

    public string SearchCode(
        [Description("Texto exato a procurar nos arquivos do repositorio (case-insensitive).")]
        string query,
        [Description("Pasta relativa inicial para busca (padrao: '.').")]
        string relativePath = ".")
    {
        _onToolCall?.Invoke($"search_code('{query}', '{relativePath}')");

        if (string.IsNullOrWhiteSpace(query))
        {
            return "ERRO: informe um termo de busca nao vazio.";
        }

        try
        {
            var root = _guard.ResolveDirectoryPath(relativePath);
            if (!Directory.Exists(root))
            {
                return $"ERRO: Diretorio '{relativePath}' nao encontrado.";
            }

            var files = new List<string>();
            CollectFiles(root, null, files);

            var matches = new List<string>();
            foreach (var rel in files)
            {
                if (matches.Count >= MaxSearchMatches)
                {
                    break;
                }

                SearchInFile(rel, query.Trim(), matches);
            }

            return matches.Count == 0
                ? $"Nenhuma ocorrencia de '{query}' encontrada."
                : string.Join(Environment.NewLine, matches);
        }
        catch (UnauthorizedAccessException ex)
        {
            return $"BLOQUEADO: {ex.Message}";
        }
    }

    private void CollectFiles(string directory, string? pattern, List<string> results)
    {
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory).OrderBy(static p => p, StringComparer.OrdinalIgnoreCase))
        {
            if (results.Count > MaxListEntries)
            {
                return;
            }

            var name = Path.GetFileName(entry);
            if (_guard.IsBlockedSegment(name))
            {
                continue;
            }

            if (Directory.Exists(entry))
            {
                CollectFiles(entry, pattern, results);
                continue;
            }

            if (string.IsNullOrWhiteSpace(pattern)
                || FileSystemName.MatchesSimpleExpression(pattern, name, ignoreCase: true))
            {
                results.Add(_guard.ToRelativePath(entry));
            }
        }
    }

    private void SearchInFile(string relativeFile, string query, List<string> matches)
    {
        var fullPath = _guard.ResolveFilePath(relativeFile);
        var lineNumber = 0;

        foreach (var line in File.ReadLines(fullPath))
        {
            lineNumber++;
            if (line.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add($"{relativeFile}:{lineNumber}: {line.Trim()}");
                if (matches.Count >= MaxSearchMatches)
                {
                    return;
                }
            }
        }
    }
}
