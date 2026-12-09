using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace SimpleZipDrive.Views;

/// <summary>
///     Dialog for editing application settings such as RAM cache limit, mount type, mount backend,
///     cross-integrity security, and auto-open behavior.
/// </summary>
// Event handlers are wired from SettingsWindow.axaml (Click attributes), which ReSharper does
// not trace; suppress its unused-member inspection for them.
[SuppressMessage("ReSharper", "UnusedMember.Local")]
public partial class SettingsWindow : Window
{
    private readonly ISettingsService _settingsService;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SettingsWindow" /> class,
    ///     populating controls with the current persisted settings.
    /// </summary>
    public SettingsWindow()
    {
        InitializeComponent();
        _settingsService = ServiceProvider.Get<ISettingsService>();

        var settings = _settingsService.Settings;
        RamLimitTextBox.Text = settings.MaxMemoryPerFileMb.ToString(CultureInfo.InvariantCulture);

        MountTypeComboBox.Items.Add("Drive Letter");
        MountTypeComboBox.Items.Add("Folder");
        MountTypeComboBox.SelectedIndex = settings.DefaultMountType == MountType.Folder ? 1 : 0;

        PopulateBackends(settings.MountBackend);

        AutoOpenCheckBox.IsChecked = settings.AutoOpenMountedDrive;
        CrossIntegrityCheckBox.IsChecked = settings.CrossIntegrityMount;
        MountFolderTextBox.Text = settings.CrossIntegrityMountFolder;
    }

    private void PopulateBackends(MountBackend current)
    {
        // Only offer the backends that exist on this platform: Dokan/WinFsp on Windows,
        // FUSE on Linux/macOS. (A settings file moved between platforms is normalized on load.)
        var options = OperatingSystem.IsWindows()
            ? new (string Label, MountBackend Value)[]
            {
                ("Auto (prefers WinFsp)", MountBackend.Auto),
                ("Dokan (default)", MountBackend.Dokan),
                ("WinFsp", MountBackend.WinFsp)
            }
            : new (string Label, MountBackend Value)[]
            {
                ("Auto", MountBackend.Auto),
                ("FUSE (libfuse3/macFUSE)", MountBackend.Fuse)
            };

        var selectedIndex = 0;
        for (var i = 0; i < options.Length; i++)
        {
            var (label, value) = options[i];
            MountBackendComboBox.Items.Add(new ComboBoxItem { Content = label, Tag = value });
            if (value == current) selectedIndex = i;
        }

        MountBackendComboBox.SelectedIndex = selectedIndex;
        BackendHintText.Text = OperatingSystem.IsWindows()
            ? "Windows defaults to Dokan. Auto picks WinFsp when installed, otherwise Dokan. " +
              "Install the driver for the backend you want to use."
            : "FUSE (libfuse3/macFUSE) is used on Linux/macOS.";
    }

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (long.TryParse(RamLimitTextBox.Text, CultureInfo.InvariantCulture, out var value) && value > 0)
            {
                var settings = _settingsService.Settings;
                settings.MaxMemoryPerFileMb = value;
                settings.DefaultMountType =
                    MountTypeComboBox.SelectedIndex == 1 ? MountType.Folder : MountType.DriveLetter;
                settings.MountBackend = MountBackendComboBox.SelectedItem is ComboBoxItem { Tag: MountBackend backend }
                    ? backend
                    : MountBackend.Auto;
                settings.AutoOpenMountedDrive = AutoOpenCheckBox.IsChecked == true;
                settings.CrossIntegrityMount = CrossIntegrityCheckBox.IsChecked == true;
                settings.CrossIntegrityMountFolder = MountFolderTextBox.Text?.Trim() ?? string.Empty;
                _settingsService.SaveSettings();

                var actualValue = settings.MaxMemoryPerFileMb;
                var loggingService = ServiceProvider.TryGet<ILoggingService>();
                loggingService?.Log($"{AppTheme.Section("SETTINGS")}");

                if (actualValue < value)
                {
                    var availableMemoryMb = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024 / 1024;
                    loggingService?.Log(
                        $"RAM limit per file capped to {actualValue} MB (90% of available {availableMemoryMb} MB system memory).");
                    loggingService?.Log($"Entered value {value} MB exceeded safe limits and was adjusted.");
                }
                else
                {
                    loggingService?.Log(
                        $"RAM limit per file updated to {actualValue} MB. New mounts will use this value.");
                }

                loggingService?.Log(
                    $"Default mount type set to: {(settings.DefaultMountType == MountType.Folder ? "Folder" : "Drive Letter")}.");

                loggingService?.Log($"Mount backend set to: {settings.MountBackend}.");

                loggingService?.Log(
                    $"Auto-open mounted drive: {(settings.AutoOpenMountedDrive ? "Enabled" : "Disabled")}.");

                loggingService?.Log(
                    $"Cross-integrity mount: {(settings.CrossIntegrityMount ? "Enabled (folder mount with permissive DACL)" : "Disabled")}.");

                var mountFolder = settings.CrossIntegrityMountFolder;
                if (settings.CrossIntegrityMount)
                {
                    loggingService?.Log(
                        $"Cross-integrity mount folder: {(string.IsNullOrWhiteSpace(mountFolder) ? @"Default (%LOCALAPPDATA%\SimpleZipDrive\Mounts)" : mountFolder)}.");
                }

                Close();
            }
            else
            {
                MessageBox.Show("Please enter a valid positive number for the RAM limit.", "Invalid Input",
                    MessageBoxButton.Ok, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            const string context = "SettingsWindow.Save_Click: Error saving settings";
            ErrorLoggerStatic.LogErrorSync(ex, context);
            MessageBox.Show($"Error saving settings: {ex.Message}", "Error",
                MessageBoxButton.Ok, MessageBoxImage.Error);
        }
    }

    private async void BrowseMountFolder_ClickAsync(object? sender, RoutedEventArgs e)
    {
        try
        {
            var currentPath = MountFolderTextBox.Text?.Trim();
            IStorageFolder? startLocation = null;
            if (!string.IsNullOrEmpty(currentPath) && Directory.Exists(currentPath))
                startLocation = await StorageProvider.TryGetFolderFromPathAsync(currentPath);

            var folders = await StoragePickerHelper.TryOpenAsync(
                () => StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = "Select Cross-Integrity Mount Folder",
                    AllowMultiple = false,
                    SuggestedStartLocation = startLocation
                }),
                "Select Cross-Integrity Mount Folder");

            if (folders is { Count: > 0 } && folders[0].TryGetLocalPath() is { } folderPath)
                MountFolderTextBox.Text = folderPath;
        }
        catch (Exception ex)
        {
            ErrorLoggerStatic.ReportSilentException(ex, "SettingsWindow.BrowseMountFolder_Click failed", true);
        }
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
