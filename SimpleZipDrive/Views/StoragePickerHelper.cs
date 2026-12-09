using System.Runtime.InteropServices;

namespace SimpleZipDrive.Views;

/// <summary>
///     Runs the Avalonia file and folder pickers defensively.
/// </summary>
/// <remarks>
///     Avalonia's Win32 storage provider queries <c>IFileDialog::GetFileTypeIndex</c> immediately
///     after the dialog closes. On some Windows shell builds that COM call fails with
///     <see cref="COMException" /> ("GetFileTypeIndex failed") even though the dialog worked,
///     which would otherwise abort the calling command and be reported as a mount failure
///     (bug report #70965). A failed pick is retried once; if the shell still refuses, the user
///     gets an explanation instead of an exception.
/// </remarks>
internal static class StoragePickerHelper
{
    internal const int MaxAttempts = 2;

    /// <summary>
    ///     Opens a picker, retrying once when the native dialog fails, and reports a friendly
    ///     warning if the dialog cannot be completed.
    /// </summary>
    /// <typeparam name="T">The picked item type (file or folder).</typeparam>
    /// <param name="openAsync">Opens the dialog and returns its selection.</param>
    /// <param name="dialogTitle">The dialog title, used in diagnostics and the warning text.</param>
    /// <returns>The selection, or <see langword="null" /> when the dialog could not be completed.</returns>
    public static Task<IReadOnlyList<T>?> TryOpenAsync<T>(
        Func<Task<IReadOnlyList<T>>> openAsync,
        string dialogTitle)
    {
        return TryOpenAsync(openAsync, dialogTitle, static (_, title) => ShowFailure(title));
    }

    /// <summary>
    ///     Testable overload that lets callers supply their own failure handler.
    /// </summary>
    /// <typeparam name="T">The picked item type (file or folder).</typeparam>
    /// <param name="openAsync">Opens the dialog and returns its selection.</param>
    /// <param name="dialogTitle">The dialog title, used in diagnostics and the warning text.</param>
    /// <param name="onFailure">Invoked once when the dialog still fails after the final attempt.</param>
    /// <returns>The selection, or <see langword="null" /> when the dialog could not be completed.</returns>
    internal static async Task<IReadOnlyList<T>?> TryOpenAsync<T>(
        Func<Task<IReadOnlyList<T>>> openAsync,
        string dialogTitle,
        Action<COMException, string>? onFailure)
    {
        ArgumentNullException.ThrowIfNull(openAsync);

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                return await openAsync();
            }
            catch (COMException ex) when (attempt < MaxAttempts)
            {
                DiagnosticLogger.Log(ex,
                    $"StoragePickerHelper: '{dialogTitle}' failed on attempt {attempt} of {MaxAttempts}; retrying");
            }
            catch (COMException ex)
            {
                DiagnosticLogger.Log(ex,
                    $"StoragePickerHelper: '{dialogTitle}' failed on attempt {attempt} of {MaxAttempts}; giving up");
                onFailure?.Invoke(ex, dialogTitle);
                return null;
            }
        }

        return null;
    }

    private static void ShowFailure(string dialogTitle)
    {
        MessageBox.Show(
            $"Windows reported an error while showing the \"{dialogTitle}\" dialog.\n\n" +
            "Please try again. If the problem persists, restart the application.",
            "Dialog Error", MessageBoxButton.Ok, MessageBoxImage.Warning);
    }
}
