using System.Runtime.InteropServices;
using SimpleZipDrive.Views;

namespace SimpleZipDrive.Tests;

/// <summary>
///     Tests for <see cref="StoragePickerHelper" />, which guards the Avalonia storage pickers
///     against the native "GetFileTypeIndex failed" COM failure (bug report #70965).
/// </summary>
public class StoragePickerHelperTests
{
    [Fact]
    public async Task TryOpenAsync_Success_ReturnsSelectionAndCallsPickerOnce()
    {
        var calls = 0;
        var expected = new[] { "picked.zip" };
        var failures = new List<COMException>();

        var result = await StoragePickerHelper.TryOpenAsync(
            () =>
            {
                calls++;
                return Task.FromResult<IReadOnlyList<string>>(expected);
            },
            "Select Archive File",
            (ex, _) => failures.Add(ex));

        Assert.Same(expected, result);
        Assert.Equal(1, calls);
        Assert.Empty(failures);
    }

    [Fact]
    public async Task TryOpenAsync_EmptySelection_ReturnsEmptyList()
    {
        var failures = new List<COMException>();

        var result = await StoragePickerHelper.TryOpenAsync(
            () => Task.FromResult<IReadOnlyList<string>>([]),
            "Select Archive File",
            (ex, _) => failures.Add(ex));

        Assert.NotNull(result);
        Assert.Empty(result);
        Assert.Empty(failures);
    }

    [Fact]
    public async Task TryOpenAsync_FirstAttemptFails_RetriesAndReturnsSelection()
    {
        var calls = 0;
        var expected = new[] { "picked.zip" };
        var failures = new List<COMException>();

        var result = await StoragePickerHelper.TryOpenAsync(
            () =>
            {
                calls++;
                if (calls == 1)
                    throw new COMException("GetFileTypeIndex failed");

                return Task.FromResult<IReadOnlyList<string>>(expected);
            },
            "Select Archive File",
            (ex, _) => failures.Add(ex));

        Assert.Same(expected, result);
        Assert.Equal(2, calls);
        Assert.Empty(failures);
    }

    [Fact]
    public async Task TryOpenAsync_AllAttemptsFail_ReturnsNullAndReportsOnce()
    {
        var calls = 0;
        var failure = new COMException("GetFileTypeIndex failed");
        var failures = new List<COMException>();
        string? reportedTitle = null;

        var result = await StoragePickerHelper.TryOpenAsync<string>(
            () =>
            {
                calls++;
                throw failure;
            },
            "Select Archive File",
            (ex, title) =>
            {
                failures.Add(ex);
                reportedTitle = title;
            });

        Assert.Null(result);
        Assert.Equal(StoragePickerHelper.MaxAttempts, calls);
        Assert.Same(failure, Assert.Single(failures));
        Assert.Equal("Select Archive File", reportedTitle);
    }

    [Fact]
    public async Task TryOpenAsync_NonComException_PropagatesWithoutRetry()
    {
        var calls = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            StoragePickerHelper.TryOpenAsync<string>(
                () =>
                {
                    calls++;
                    throw new InvalidOperationException("Unexpected picker failure");
                },
                "Select Archive File",
                (_, _) => { }));

        Assert.Equal(1, calls);
    }
}
