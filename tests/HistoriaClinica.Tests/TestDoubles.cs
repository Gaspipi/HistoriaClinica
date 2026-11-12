using Avalonia.Platform.Storage;
using HistoriaClinica.App.Services;
using HistoriaClinica.Core.Models;
using HistoriaClinica.Core.Repositories;
using HistoriaClinica.Core.Services;

namespace HistoriaClinica.Tests;

internal sealed class FakePacienteRepository : IPacienteRepository
{
    private readonly Dictionary<string, Paciente> _pacientes = new(StringComparer.Ordinal);

    public IReadOnlyCollection<Paciente> Pacientes => _pacientes.Values;

    public string? UltimaConsulta { get; private set; }

    public bool FallarBusqueda { get; set; }

    public TaskCompletionSource? BusquedaPendiente { get; set; }

    public void Agregar(Paciente paciente) => _pacientes[paciente.Dni] = paciente;

    public Task<IReadOnlyList<string>> GetDnisAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(_pacientes.Keys.OrderBy(dni => dni).ToList());

    public Task<Paciente?> GetByDniAsync(string dni, CancellationToken cancellationToken = default) =>
        Task.FromResult(_pacientes.TryGetValue(dni, out var paciente) ? paciente : null);

    public async Task<IReadOnlyList<Paciente>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        UltimaConsulta = query;

        if (FallarBusqueda)
        {
            throw new InvalidOperationException("falla de búsqueda");
        }

        if (BusquedaPendiente is { } pendiente)
        {
            await pendiente.Task;
        }

        return _pacientes.Values
            .Where(p => p.Nombre.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        p.Apellido.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        p.Dni.StartsWith(query, StringComparison.Ordinal))
            .OrderBy(p => p.Apellido)
            .ThenBy(p => p.Nombre)
            .ToList();
    }

    public Task SaveAsync(Paciente paciente, CancellationToken cancellationToken = default)
    {
        _pacientes[paciente.Dni] = paciente;
        return Task.CompletedTask;
    }
}

internal sealed class FakeFichaRepository : IFichaRepository
{
    private readonly List<FichaDiaria> _fichas = new();
    private int _siguienteId = 1;

    public IReadOnlyCollection<FichaDiaria> Fichas => _fichas;

    public FichaDiaria? UltimaGuardada { get; private set; }

    public int? UltimoIdEliminado { get; private set; }

    public bool FallarBorrado { get; set; }

    public FichaDiaria Agregar(FichaDiaria ficha)
    {
        if (ficha.Id == 0)
        {
            ficha.Id = _siguienteId++;
        }

        _fichas.Add(ficha);
        return ficha;
    }

    public Task<IReadOnlyList<FichaDiaria>> GetByDniAsync(string dni, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<FichaDiaria>>(_fichas
            .Where(ficha => ficha.Dni == dni)
            .OrderByDescending(ficha => ficha.Fecha)
            .ThenByDescending(ficha => ficha.Id)
            .ToList());

    public Task<FichaDiaria?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_fichas.FirstOrDefault(ficha => ficha.Id == id));

    public Task SaveAsync(FichaDiaria ficha, CancellationToken cancellationToken = default)
    {
        if (ficha.Id == 0)
        {
            ficha.Id = _siguienteId++;
        }

        var indice = _fichas.FindIndex(actual => actual.Id == ficha.Id);
        if (indice >= 0)
        {
            _fichas[indice] = ficha;
        }
        else
        {
            _fichas.Add(ficha);
        }

        UltimaGuardada = ficha;
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (FallarBorrado)
        {
            throw new InvalidOperationException("falla de borrado");
        }

        UltimoIdEliminado = id;
        return Task.FromResult(_fichas.RemoveAll(ficha => ficha.Id == id) > 0);
    }
}

internal sealed class FakeDialogService : IDialogService
{
    public Paciente? PacienteResultado { get; set; }

    public FichaDiaria? FichaResultado { get; set; }

    public bool ConfirmarResultado { get; set; } = true;

    public int Confirmaciones { get; private set; }

    public Paciente? PacienteSolicitado { get; private set; }

    public FichaDiaria? FichaSolicitada { get; private set; }

    public string? NombrePacienteSolicitado { get; private set; }

    public bool? EsNuevoSolicitado { get; private set; }

    public string? UltimoMensajeConfirmacion { get; private set; }

    public bool? UltimaConfirmacionDestructiva { get; private set; }

    public int PreferenciasMostradas { get; private set; }

    public Task<Paciente?> ShowPatientEditorAsync(Paciente paciente, bool esNuevo)
    {
        PacienteSolicitado = paciente;
        EsNuevoSolicitado = esNuevo;
        return Task.FromResult(PacienteResultado);
    }

    public Task<FichaDiaria?> ShowFichaEditorAsync(
        FichaDiaria ficha,
        bool esNuevo,
        string nombrePaciente = "")
    {
        FichaSolicitada = ficha;
        EsNuevoSolicitado = esNuevo;
        NombrePacienteSolicitado = nombrePaciente;
        return Task.FromResult(FichaResultado);
    }

    public Task<bool> ConfirmAsync(
        string titulo,
        string mensaje,
        string aceptar = "Sí",
        string cancelar = "No",
        bool esDestructiva = false)
    {
        Confirmaciones++;
        UltimoMensajeConfirmacion = mensaje;
        UltimaConfirmacionDestructiva = esDestructiva;
        return Task.FromResult(ConfirmarResultado);
    }

    public Task ShowPreferencesAsync()
    {
        PreferenciasMostradas++;
        return Task.CompletedTask;
    }

    public int DataMaintenanceMostrados { get; private set; }

    public int MantenimientosMostrados { get; private set; }

    public Exception? ErrorAlMostrarMantenimiento { get; set; }

    public Task ShowDataMaintenanceAsync()
    {
        DataMaintenanceMostrados++;
        MantenimientosMostrados++;

        if (ErrorAlMostrarMantenimiento is not null)
        {
            throw ErrorAlMostrarMantenimiento;
        }

        return Task.CompletedTask;
    }

    public List<(string Titulo, string Mensaje)> MensajesInfo { get; } = new();

    public Task ShowErrorAsync(string titulo, string mensaje) => Task.CompletedTask;

    public Task ShowInfoAsync(string titulo, string mensaje)
    {
        MensajesInfo.Add((titulo, mensaje));
        return Task.CompletedTask;
    }

    public string? RutaGuardado { get; set; }

    public int GuardadosSolicitados { get; private set; }

    public string? UltimoTituloGuardado { get; private set; }

    public string? UltimoNombreSugerido { get; private set; }

    public string? UltimaExtension { get; private set; }

    public Task<string?> ShowSaveFileDialogAsync(
        string titulo,
        string nombreSugerido,
        string extension = ".html",
        CancellationToken cancellationToken = default)
    {
        GuardadosSolicitados++;
        UltimoTituloGuardado = titulo;
        UltimoNombreSugerido = nombreSugerido;
        UltimaExtension = extension;
        return Task.FromResult(RutaGuardado);
    }

    public string? RutaApertura { get; set; }

    public int AperturasSolicitadas { get; private set; }

    public string? UltimoTituloApertura { get; private set; }

    public IReadOnlyList<FilePickerFileType>? UltimosTiposArchivo { get; private set; }

    public Task<string?> ShowOpenFileDialogAsync(
        string titulo,
        IReadOnlyList<FilePickerFileType>? fileTypes = null,
        CancellationToken cancellationToken = default)
    {
        AperturasSolicitadas++;
        UltimoTituloApertura = titulo;
        UltimosTiposArchivo = fileTypes;
        return Task.FromResult(RutaApertura);
    }
}

internal sealed class FakeClipboardService : IClipboardService
{
    public string? Texto { get; private set; }

    public Task CopiarAsync(string texto)
    {
        Texto = texto;
        return Task.CompletedTask;
    }
}

internal sealed class FakeAppNavigator : IAppNavigator
{
    public int VecesAuth { get; private set; }

    public int VecesMain { get; private set; }

    public void ShowAuth() => VecesAuth++;

    public void ShowMain() => VecesMain++;
}

internal sealed class FakeDataMaintenanceService : IDataMaintenanceService
{
    public string DatabasePath { get; set; } = Path.Combine(Path.GetTempPath(), "Historia.db");

    public bool CarpetaAbierta { get; private set; }

    public bool CopiaCreada { get; private set; }

    public string RutaCopia { get; set; } = string.Empty;

    private Func<string, CancellationToken, Task<string>> _restaurarBackupAsyncDelegate =
        (backupPath, _) => Task.FromResult(string.Empty);

    private Func<CancellationToken, Task<IReadOnlyList<BackupInfo>>> _listarBackupsAsyncDelegate =
        _ => Task.FromResult<IReadOnlyList<BackupInfo>>(Array.Empty<BackupInfo>());

    public Task<string> CrearCopiaSeguridadAsync(CancellationToken cancellationToken = default)
    {
        CopiaCreada = true;
        return Task.FromResult(RutaCopia ?? string.Empty);
    }

    public Task<string> RestaurarBackupAsync(string backupPath, CancellationToken cancellationToken = default)
    {
        CopiaCreada = true;
        return _restaurarBackupAsyncDelegate(backupPath, cancellationToken);
    }

    public Task<IReadOnlyList<BackupInfo>> ListarBackupsAsync(CancellationToken cancellationToken = default) =>
        _listarBackupsAsyncDelegate(cancellationToken);

    public Func<string, CancellationToken, Task<string>> RestaurarBackupAsyncDelegate
    {
        get => _restaurarBackupAsyncDelegate;
        set => _restaurarBackupAsyncDelegate = value;
    }

    public Func<CancellationToken, Task<IReadOnlyList<BackupInfo>>> ListarBackupsAsyncDelegate
    {
        get => _listarBackupsAsyncDelegate;
        set => _listarBackupsAsyncDelegate = value;
    }

    public void AbrirCarpetaDatos() => CarpetaAbierta = true;
}

internal sealed class FakeUserPreferencesService : IUserPreferencesService
{
    public AppTheme Tema { get; set; } = AppTheme.System;

    public AppTextSize TamanoTexto { get; set; } = AppTextSize.Normal;

    public bool Guardado { get; set; }

    public string? UltimoMensajeError { get; set; }

    public bool Guardar(AppTheme tema, AppTextSize tamanoTexto)
    {
        UltimoMensajeError = null;

        if (!Enum.IsDefined(tema))
        {
            tema = AppTheme.System;
        }

        if (!Enum.IsDefined(tamanoTexto))
        {
            tamanoTexto = AppTextSize.Normal;
        }

        Guardado = true;
        Tema = tema;
        TamanoTexto = tamanoTexto;
        return true;
    }

    public void Inicializar()
    {
        Tema = AppTheme.System;
        TamanoTexto = AppTextSize.Normal;
    }
}

internal sealed class FakePdfExportService : IPdfExportService
{
    public string? UltimaRuta { get; private set; }

    public IReadOnlyList<FichaDiaria>? FichasSolicitadas { get; private set; }

    public int Exportaciones { get; private set; }

    public byte[] GenerarPdf(Paciente paciente, FichaDiaria? ficha) => Array.Empty<byte>();

    public byte[] GenerarHistoriaClinica(Paciente paciente, IReadOnlyList<FichaDiaria> fichas) => Array.Empty<byte>();

    public Task<byte[]> GenerarPdfAsync(Paciente paciente, FichaDiaria? ficha, CancellationToken cancellationToken = default) =>
        Task.FromResult(Array.Empty<byte>());

    public Task ExportarAsync(Paciente paciente, FichaDiaria? ficha, string rutaArchivo, CancellationToken cancellationToken = default)
    {
        Exportaciones++;
        UltimaRuta = rutaArchivo;
        return Task.CompletedTask;
    }

    public Task ExportarHistoriaClinicaAsync(
        Paciente paciente,
        IReadOnlyList<FichaDiaria> fichas,
        string rutaArchivo,
        CancellationToken cancellationToken = default)
    {
        Exportaciones++;
        UltimaRuta = rutaArchivo;
        FichasSolicitadas = fichas;
        return Task.CompletedTask;
    }

    public Task<string?> ExportarAsync(Paciente paciente, FichaDiaria? ficha, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(null);

    public Task ExportarPdfAsync(Paciente paciente, FichaDiaria? ficha, string rutaArchivo, CancellationToken cancellationToken = default) =>
        ExportarAsync(paciente, ficha, rutaArchivo, cancellationToken);

    public Task<string?> ExportarPdfAsync(Paciente paciente, FichaDiaria? ficha, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(null);
}
