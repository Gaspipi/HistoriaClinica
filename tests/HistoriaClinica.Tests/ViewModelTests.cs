using CommunityToolkit.Mvvm.Input;
using HistoriaClinica.App.Services;
using HistoriaClinica.App.ViewModels;
using HistoriaClinica.Core.Models;
using HistoriaClinica.Core.Repositories;
using HistoriaClinica.Core.Services;
using Microsoft.Extensions.Logging;
using Xunit;

namespace HistoriaClinica.Tests;

public class PreferencesViewModelTests
{
    [Fact]
    public void Constructor_InicializaTemaValido()
    {
        var preferencias = new FakeUserPreferencesService();
        preferencias.Tema = AppTheme.Light;
        preferencias.TamanoTexto = AppTextSize.Grande;

        var viewModel = new PreferencesViewModel(preferencias);

        Assert.Equal(1, viewModel.TemaSeleccionado);
        Assert.Equal(1, viewModel.TamanoTextoSeleccionado);
        Assert.Null(viewModel.MensajeError);
    }

    [Fact]
    public void Constructor_AceptaTamanoValido()
    {
        var preferencias = new FakeUserPreferencesService();
        preferencias.Tema = AppTheme.Dark;
        preferencias.TamanoTexto = AppTextSize.Grande; // 1 (válido)

        var viewModel = new PreferencesViewModel(preferencias);

        Assert.Equal(2, viewModel.TemaSeleccionado);
        Assert.Equal(1, viewModel.TamanoTextoSeleccionado);
        Assert.Null(viewModel.MensajeError);
    }

    [Fact]
    public void Constructor_UsaSystemComoDefault()
    {
        var preferencias = new FakeUserPreferencesService();
        preferencias.Tema = AppTheme.System;

        var viewModel = new PreferencesViewModel(preferencias);

        Assert.Equal(0, viewModel.TemaSeleccionado);
        Assert.Equal(0, viewModel.TamanoTextoSeleccionado);
    }

    [Fact]
    public void Guardar_CierraSolicitado()
    {
        var preferencias = new FakeUserPreferencesService();
        var viewModel = new PreferencesViewModel(preferencias);

        viewModel.GuardarCommand.Execute(null);

        Assert.True(viewModel.CloseRequestedInvoked);
    }

    [Fact]
    public void Guardar_EsperaDevolucionServicio()
    {
        var preferencias = new FakeUserPreferencesService();
        var viewModel = new PreferencesViewModel(preferencias);

        viewModel.GuardarCommand.Execute(null);

        Assert.True(viewModel.CloseRequestedInvoked);
    }

    [Fact]
    public void Restablecer_ResetaValores()
    {
        var preferencias = new FakeUserPreferencesService();
        var viewModel = new PreferencesViewModel(preferencias);
        viewModel.TemaSeleccionado = 2;
        viewModel.TamanoTextoSeleccionado = 2;

        viewModel.RestablecerCommand.Execute(null);

        Assert.Equal(0, viewModel.TemaSeleccionado);
        Assert.Equal(0, viewModel.TamanoTextoSeleccionado);
    }

    [Fact]
    public void Cancelar_CierraSolicitado()
    {
        var preferencias = new FakeUserPreferencesService();
        var viewModel = new PreferencesViewModel(preferencias);

        viewModel.CancelarCommand.Execute(null);

        Assert.True(viewModel.CloseRequestedInvoked);
    }

    [Fact]
    public void Temas_TieneTresOpciones()
    {
        var viewModel = new PreferencesViewModel(new FakeUserPreferencesService());

        Assert.Equal(3, viewModel.Temas.Count);
        Assert.Contains("Según el sistema", viewModel.Temas);
        Assert.Contains("Claro", viewModel.Temas);
        Assert.Contains("Oscuro", viewModel.Temas);
    }

    [Fact]
    public void TamanosTexto_TieneCuatroOpciones()
    {
        var viewModel = new PreferencesViewModel(new FakeUserPreferencesService());

        Assert.Equal(4, viewModel.TamanosTexto.Count);
        Assert.Contains("Normal (100 %)", viewModel.TamanosTexto);
        Assert.Contains("Extra grande (150 %)", viewModel.TamanosTexto);
    }

    [Fact]
    public void HayError_FalsoCuandoSinMensaje()
    {
        var viewModel = new PreferencesViewModel(new FakeUserPreferencesService());

        Assert.False(viewModel.HayError);
    }

    [Fact]
    public void HayError_VerdeCuandoConMensaje()
    {
        var viewModel = new PreferencesViewModel(new FakeUserPreferencesService());
        viewModel.MensajeError = "Algo falló";

        Assert.True(viewModel.HayError);
    }
}

public class DataMaintenanceViewModelTests
{
    [Fact]
    public void Constructor_InicializaEntidadFiltro()
    {
        var maintenance = new FakeDataMaintenanceService();
        var dialogs = new FakeDialogService();
        var logger = new FakeLogger<DataMaintenanceViewModel>();

        var viewModel = new DataMaintenanceViewModel(maintenance, dialogs, logger);

        Assert.Equal("Todas", viewModel.EntidadFiltro);
    }

    [Fact]
    public void Constructor_AceptaAuditRepositoryNulo()
    {
        var maintenance = new FakeDataMaintenanceService();
        var dialogs = new FakeDialogService();
        var logger = new FakeLogger<DataMaintenanceViewModel>();

        var viewModel = new DataMaintenanceViewModel(maintenance, dialogs, logger, auditRepository: null);

        Assert.NotNull(viewModel);
        Assert.Empty(viewModel.AuditLogs);
    }

    [Fact]
    public async Task Inicializar_CargaBackups()
    {
        var maintenance = new FakeDataMaintenanceService();
        maintenance.ListarBackupsAsyncDelegate = _ => Task.FromResult<IReadOnlyList<BackupInfo>>(
            new[] { new BackupInfo("C:/backup.db", "Historia.db.bak", DateTime.UtcNow, 1024) });

        var dialogs = new FakeDialogService();
        var logger = new FakeLogger<DataMaintenanceViewModel>();

        var viewModel = new DataMaintenanceViewModel(maintenance, dialogs, logger);

        await viewModel.InicializarAsync();

        Assert.Single(viewModel.Backups);
        Assert.Equal("Historia.db.bak", viewModel.Backups[0].FileName);
    }

    [Fact]
    public async Task Cargar_CargaBackups()
    {
        var maintenance = new FakeDataMaintenanceService();
        maintenance.ListarBackupsAsyncDelegate = _ => Task.FromResult<IReadOnlyList<BackupInfo>>(
            new[] { new BackupInfo("C:/v2.db", "Historia_v2.db.bak", DateTime.UtcNow, 2048) });

        var dialogs = new FakeDialogService();
        var logger = new FakeLogger<DataMaintenanceViewModel>();

        var viewModel = new DataMaintenanceViewModel(maintenance, dialogs, logger);

        await viewModel.CargarAsync();

        Assert.Single(viewModel.Backups);
    }

    [Fact]
    public void EntidadesAudit_TieneTresOpciones()
    {
        var viewModel = new DataMaintenanceViewModel(
            new FakeDataMaintenanceService(),
            new FakeDialogService(),
            new FakeLogger<DataMaintenanceViewModel>());

        Assert.Equal(3, viewModel.EntidadesAudit.Count);
        Assert.Contains("Todas", viewModel.EntidadesAudit);
        Assert.Contains("Pacientes", viewModel.EntidadesAudit);
        Assert.Contains("FichasDiarias", viewModel.EntidadesAudit);
    }

    [Fact]
    public async Task RestaurarBackup_ConfirmaYRestaura()
    {
        var maintenance = new FakeDataMaintenanceService();
        var dialogs = new FakeDialogService();
        dialogs.ConfirmarResultado = true;
        var logger = new FakeLogger<DataMaintenanceViewModel>();

        var viewModel = new DataMaintenanceViewModel(maintenance, dialogs, logger);

        viewModel.Backups.Add(new BackupInfo("C:/test.db", "Historia.db.bak", DateTime.UtcNow, 1024));
        viewModel.BackupSeleccionado = viewModel.Backups[0];

        var command = (IAsyncRelayCommand)viewModel.RestaurarBackupCommand;
        await command.ExecuteAsync(null);

        Assert.True(maintenance.CopiaCreada);
        Assert.Contains("restaurado correctamente", viewModel.MensajeEstado);
    }

    [Fact]
    public void RestaurarBackup_SinSeleccionadoNoRestaura()
    {
        var maintenance = new FakeDataMaintenanceService();
        var dialogs = new FakeDialogService();
        var logger = new FakeLogger<DataMaintenanceViewModel>();

        var viewModel = new DataMaintenanceViewModel(maintenance, dialogs, logger);

        viewModel.RestaurarBackupCommand.Execute(null);

        Assert.False(maintenance.CopiaCreada);
    }

    [Fact]
    public void RestaurarBackup_ConfirmacionCanceladaNoRestaura()
    {
        var maintenance = new FakeDataMaintenanceService();
        var dialogs = new FakeDialogService();
        dialogs.ConfirmarResultado = false;
        var logger = new FakeLogger<DataMaintenanceViewModel>();

        var viewModel = new DataMaintenanceViewModel(maintenance, dialogs, logger);

        viewModel.Backups.Add(new BackupInfo("C:/test.db", "Historia.db.bak", DateTime.UtcNow, 1024));
        viewModel.BackupSeleccionado = viewModel.Backups[0];

        var command = (IAsyncRelayCommand)viewModel.RestaurarBackupCommand;
        command.Execute(null);

        Assert.False(maintenance.CopiaCreada);
    }

    [Fact]
    public void Cerrar_CierraSolicitado()
    {
        var viewModel = new DataMaintenanceViewModel(
            new FakeDataMaintenanceService(),
            new FakeDialogService(),
            new FakeLogger<DataMaintenanceViewModel>());

        viewModel.CerrarCommand.Execute(null);

        Assert.True(viewModel.CloseRequestedInvoked);
    }

    [Fact]
    public void HayError_FalsoCuandoSinMensaje()
    {
        var viewModel = new DataMaintenanceViewModel(
            new FakeDataMaintenanceService(),
            new FakeDialogService(),
            new FakeLogger<DataMaintenanceViewModel>());

        Assert.False(viewModel.HayError);
    }

    [Fact]
    public void HayError_VerdeCuandoConMensaje()
    {
        var viewModel = new DataMaintenanceViewModel(
            new FakeDataMaintenanceService(),
            new FakeDialogService(),
            new FakeLogger<DataMaintenanceViewModel>());
        viewModel.MensajeError = "Error de disco";

        Assert.True(viewModel.HayError);
    }

    [Fact]
    public void HayMensajeEstado_VerdeCuandoConMensaje()
    {
        var viewModel = new DataMaintenanceViewModel(
            new FakeDataMaintenanceService(),
            new FakeDialogService(),
            new FakeLogger<DataMaintenanceViewModel>());
        viewModel.MensajeEstado = "Operación completada";

        Assert.True(viewModel.HayMensajeEstado);
    }

    [Fact]
    public void HayMensajeEstado_FalsoCuandoSinMensaje()
    {
        var viewModel = new DataMaintenanceViewModel(
            new FakeDataMaintenanceService(),
            new FakeDialogService(),
            new FakeLogger<DataMaintenanceViewModel>());

        Assert.False(viewModel.HayMensajeEstado);
    }
}

internal sealed class FakeLogger<T> : ILogger<T>, ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        // Silencioso
    }
}
