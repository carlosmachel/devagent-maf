namespace DevAgent;

/// <summary>
/// Guarda deterministica de caminhos: impede path traversal (../),
/// caminhos absolutos, symlinks externos e acesso a pastas bloqueadas (.git, bin, obj).
/// Seguranca de filesystem mora em C#, nunca no prompt.
/// </summary>
public sealed class WorkspacePathGuard
{
    private static readonly HashSet<string> BlockedSegments = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git",
        "bin",
        "obj"
    };

    private static readonly StringComparison PathComparison = OperatingSystem.IsLinux()
        ? StringComparison.Ordinal
        : StringComparison.OrdinalIgnoreCase;

    private readonly string _rootWithSeparator;

    public WorkspacePathGuard(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        RootDirectory = Path.GetFullPath(rootDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        _rootWithSeparator = RootDirectory + Path.DirectorySeparatorChar;
    }

    public string RootDirectory { get; }

    public string ResolveFilePath(string relativePath)
    {
        var fullPath = ResolveWithinRoot(relativePath, allowRoot: false);
        EnsureNoBlockedSegment(fullPath);
        EnsureNoExternalSymlink(fullPath);
        return fullPath;
    }

    public string ResolveDirectoryPath(string relativePath)
    {
        var effective = string.IsNullOrWhiteSpace(relativePath) ? "." : relativePath.Trim();
        var fullPath = ResolveWithinRoot(effective, allowRoot: true);
        EnsureNoBlockedSegment(fullPath);
        EnsureNoExternalSymlink(fullPath);
        return fullPath;
    }

    public bool IsBlockedSegment(string name) => BlockedSegments.Contains(name);

    public string ToRelativePath(string fullPath) =>
        Path.GetRelativePath(RootDirectory, fullPath).Replace('\\', '/');

    private string ResolveWithinRoot(string relativePath, bool allowRoot)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || relativePath.Contains('\0'))
        {
            throw new UnauthorizedAccessException("Caminho vazio ou invalido.");
        }

        var trimmed = relativePath.Trim();
        if (Path.IsPathRooted(trimmed) || Path.IsPathFullyQualified(trimmed))
        {
            throw new UnauthorizedAccessException(
                $"Caminho absoluto '{trimmed}' bloqueado. Use apenas caminhos relativos ao workspace.");
        }

        var fullPath = Path.GetFullPath(Path.Combine(RootDirectory, trimmed))
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        var isRoot = string.Equals(fullPath, RootDirectory, PathComparison);
        var isInside = fullPath.StartsWith(_rootWithSeparator, PathComparison);

        if ((!allowRoot && isRoot) || (!isRoot && !isInside))
        {
            throw new UnauthorizedAccessException(
                $"Path traversal bloqueado: '{trimmed}' aponta para fora do workspace.");
        }

        return fullPath;
    }

    private void EnsureNoBlockedSegment(string fullPath)
    {
        if (string.Equals(fullPath, RootDirectory, PathComparison))
        {
            return;
        }

        var relative = Path.GetRelativePath(RootDirectory, fullPath);
        var segments = relative.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
        foreach (var segment in segments)
        {
            if (BlockedSegments.Contains(segment))
            {
                throw new UnauthorizedAccessException($"Acesso bloqueado ao diretorio restrito '{segment}'.");
            }
        }
    }

    private void EnsureNoExternalSymlink(string fullPath)
    {
        FileSystemInfo? info = File.Exists(fullPath)
            ? new FileInfo(fullPath)
            : Directory.Exists(fullPath)
                ? new DirectoryInfo(fullPath)
                : null;

        var target = info?.ResolveLinkTarget(returnFinalTarget: true);
        if (target is null)
        {
            return;
        }

        var resolvedTarget = Path.GetFullPath(target.FullName)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        if (!string.Equals(resolvedTarget, RootDirectory, PathComparison)
            && !resolvedTarget.StartsWith(_rootWithSeparator, PathComparison))
        {
            throw new UnauthorizedAccessException("Symlink apontando para fora do workspace bloqueado.");
        }
    }
}
