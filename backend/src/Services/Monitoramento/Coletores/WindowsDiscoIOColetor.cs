using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace ProjectManagerWeb.src.Services.Monitoramento.Coletores;

[SupportedOSPlatform("windows")]
internal class WindowsDiscoIOColetor : IDiscoIOColetor
{
    private const uint IoctlDiskPerformance = 0x00070020;
    private const uint AcessoLeituraAtributos = 0x80;
    private const uint CompartilhamentoLeitura = 0x1;
    private const uint CompartilhamentoEscrita = 0x2;
    private const uint AbrirExistente = 3;
    private const int MaximoDiscosFisicos = 16;
    private const int TamanhoDiskPerformance = 88;
    private const double UnidadesPorSegundo = 10_000_000.0;
    private const double UnidadesPorMilissegundo = 10_000.0;

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateFileW(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(
        SafeFileHandle hDevice,
        uint dwIoControlCode,
        IntPtr lpInBuffer,
        uint nInBufferSize,
        IntPtr lpOutBuffer,
        uint nOutBufferSize,
        out uint lpBytesReturned,
        IntPtr lpOverlapped);

    private readonly List<EstadoDisco> _discos = [];
    private readonly Stopwatch _cronometro = Stopwatch.StartNew();

    public WindowsDiscoIOColetor()
    {
        for (var numero = 0; numero < MaximoDiscosFisicos; numero++)
        {
            var disco = CreateFileW(
                $@"\\.\PhysicalDrive{numero}",
                AcessoLeituraAtributos,
                CompartilhamentoLeitura | CompartilhamentoEscrita,
                IntPtr.Zero,
                AbrirExistente,
                0,
                IntPtr.Zero);

            if (!disco.IsInvalid)
                _discos.Add(new EstadoDisco(disco));
        }
    }

    public (long? leituraBytesPorSegundo, long? escritaBytesPorSegundo, double? atividadePercentual, double? latenciaLeituraMs) ObterMetricas()
    {
        if (_discos.Count == 0)
            return (null, null, null, null);

        var decorridoSegundos = _cronometro.Elapsed.TotalSeconds;
        _cronometro.Restart();

        long totalBytesLidos = 0;
        long totalBytesEscritos = 0;
        long totalTempoLeitura = 0;
        long totalLeituras = 0;
        double maiorAtividade = 0;
        var possuiCalculo = false;

        var buffer = Marshal.AllocHGlobal(TamanhoDiskPerformance);
        try
        {
            foreach (var disco in _discos)
            {
                var leituraAtual = LerDisco(disco.Handle, buffer);
                if (leituraAtual is null)
                    continue;

                var atual = leituraAtual.Value;
                if (!disco.PossuiAmostraAnterior)
                {
                    disco.Salvar(atual);
                    continue;
                }

                var deltaBytesLidos = Math.Max(0, atual.BytesLidos - disco.BytesLidosAnterior);
                var deltaBytesEscritos = Math.Max(0, atual.BytesEscritos - disco.BytesEscritosAnterior);
                var deltaTempoLeitura = Math.Max(0, atual.TempoLeitura - disco.TempoLeituraAnterior);
                var deltaTempoEscrita = Math.Max(0, atual.TempoEscrita - disco.TempoEscritaAnterior);
                var deltaTempoOcioso = Math.Max(0, atual.TempoOcioso - disco.TempoOciosoAnterior);
                var deltaLeituras = Math.Max(0, atual.Leituras - disco.LeiturasAnterior);
                disco.Salvar(atual);

                if (decorridoSegundos <= 0)
                    continue;

                possuiCalculo = true;
                totalBytesLidos += deltaBytesLidos;
                totalBytesEscritos += deltaBytesEscritos;
                totalTempoLeitura += deltaTempoLeitura;
                totalLeituras += deltaLeituras;

                var atividadeDisco = CalcularAtividade(
                    deltaBytesLidos,
                    deltaBytesEscritos,
                    deltaTempoLeitura,
                    deltaTempoEscrita,
                    deltaTempoOcioso,
                    decorridoSegundos);
                maiorAtividade = Math.Max(maiorAtividade, atividadeDisco);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        if (!possuiCalculo || decorridoSegundos <= 0)
            return (null, null, null, null);

        var leitura = (long)(totalBytesLidos / decorridoSegundos);
        var escrita = (long)(totalBytesEscritos / decorridoSegundos);
        var latencia = totalLeituras > 0
            ? totalTempoLeitura / (double)totalLeituras / UnidadesPorMilissegundo
            : (double?)null;

        return (leitura, escrita, maiorAtividade, latencia);
    }

    internal static double CalcularAtividade(
        long deltaBytesLidos,
        long deltaBytesEscritos,
        long deltaTempoLeitura,
        long deltaTempoEscrita,
        long deltaTempoOcioso,
        double decorridoSegundos)
    {
        if (deltaBytesLidos == 0 && deltaBytesEscritos == 0 && deltaTempoLeitura + deltaTempoEscrita == 0)
            return 0.0;

        if (deltaTempoOcioso > 0)
            return Math.Clamp((1.0 - deltaTempoOcioso / (decorridoSegundos * UnidadesPorSegundo)) * 100.0, 0.0, 100.0);

        return Math.Clamp((deltaTempoLeitura + deltaTempoEscrita) / (decorridoSegundos * UnidadesPorSegundo) * 100.0, 0.0, 100.0);
    }

    private static AmostraDisco? LerDisco(SafeFileHandle handle, IntPtr buffer)
    {
        if (!DeviceIoControl(handle, IoctlDiskPerformance, IntPtr.Zero, 0, buffer, TamanhoDiskPerformance, out var retornado, IntPtr.Zero))
            return null;

        if (retornado < TamanhoDiskPerformance)
            return null;

        return new AmostraDisco(
            Marshal.ReadInt64(buffer, 0),
            Marshal.ReadInt64(buffer, 8),
            Marshal.ReadInt64(buffer, 16),
            Marshal.ReadInt64(buffer, 24),
            Marshal.ReadInt64(buffer, 32),
            (uint)Marshal.ReadInt32(buffer, 40));
    }

    private readonly record struct AmostraDisco(
        long BytesLidos,
        long BytesEscritos,
        long TempoLeitura,
        long TempoEscrita,
        long TempoOcioso,
        long Leituras);

    private sealed class EstadoDisco(SafeFileHandle handle)
    {
        public SafeFileHandle Handle { get; } = handle;
        public long BytesLidosAnterior { get; private set; }
        public long BytesEscritosAnterior { get; private set; }
        public long TempoLeituraAnterior { get; private set; }
        public long TempoEscritaAnterior { get; private set; }
        public long TempoOciosoAnterior { get; private set; }
        public long LeiturasAnterior { get; private set; }
        public bool PossuiAmostraAnterior { get; private set; }

        public void Salvar(AmostraDisco amostra)
        {
            BytesLidosAnterior = amostra.BytesLidos;
            BytesEscritosAnterior = amostra.BytesEscritos;
            TempoLeituraAnterior = amostra.TempoLeitura;
            TempoEscritaAnterior = amostra.TempoEscrita;
            TempoOciosoAnterior = amostra.TempoOcioso;
            LeiturasAnterior = amostra.Leituras;
            PossuiAmostraAnterior = true;
        }
    }
}
