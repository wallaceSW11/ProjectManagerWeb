using System.Reflection;
using ProjectManagerWeb.src.Utils;

namespace ProjectManagerWeb.Tests.Utils;

[CollectionDefinition("PathHelper", DisableParallelization = true)]
public class PathHelperCollectionDefinition
{
}

internal sealed class EscopoBancoTemporario : IDisposable
{
    private static readonly FieldInfo CampoBancoPath = typeof(PathHelper)
        .GetField("_bancoPath", BindingFlags.Static | BindingFlags.NonPublic)!;

    private readonly string? _valorAnterior;

    public string Diretorio { get; }
    public string CaminhoLog => Path.Combine(Diretorio, "comandos-executados.txt");

    public EscopoBancoTemporario()
    {
        _valorAnterior = (string?)CampoBancoPath.GetValue(null);
        Diretorio = Path.Combine(Path.GetTempPath(), "pmw-banco-test-" + Guid.NewGuid());
        Directory.CreateDirectory(Diretorio);
        CampoBancoPath.SetValue(null, Diretorio);
    }

    public void Dispose()
    {
        CampoBancoPath.SetValue(null, _valorAnterior);
        if (Directory.Exists(Diretorio))
            Directory.Delete(Diretorio, true);
    }
}
