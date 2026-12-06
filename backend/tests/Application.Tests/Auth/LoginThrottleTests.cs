using System.Globalization;
using Application.Services.Auth;
using Application.Services.Repositories;
using Microsoft.Extensions.Time.Testing;

namespace Application.Tests.Auth;

/// <summary>R3 / AC-3: 5 failures per normalized email within 15 minutes lock the email.</summary>
public class LoginThrottleTests
{
    private static readonly DateTimeOffset _start = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _clock = new(_start);
    private readonly InMemoryLoginAttemptRepository _attempts = new();
    private readonly LoginThrottle _throttle;

    public LoginThrottleTests()
    {
        _throttle = new LoginThrottle(_attempts, _clock);
    }

    private async Task failAsync(string email, int times, TimeSpan? step = null)
    {
        for (int i = 0; i < times; i++)
        {
            await _throttle.RecordFailureAsync(email, TestContext.Current.CancellationToken);
            if (step is not null)
                _clock.Advance(step.Value);
        }
    }

    private Task<LoginLockState> stateAsync(string email) =>
        _throttle.GetStateAsync(email, TestContext.Current.CancellationToken);

    [Fact]
    public async Task FourFailures_DoNotLock()
    {
        await failAsync("ayse@demokurum-a.test", 4);

        Assert.False((await stateAsync("ayse@demokurum-a.test")).IsLocked);
    }

    [Fact]
    public async Task FiveFailuresWithin15Minutes_Lock()
    {
        await failAsync("ayse@demokurum-a.test", 5, step: TimeSpan.FromMinutes(2));

        Assert.True((await stateAsync("ayse@demokurum-a.test")).IsLocked);
    }

    [Fact]
    public async Task Lock_LastsUntil15MinutesAfterFirstFailure()
    {
        await failAsync("ayse@demokurum-a.test", 5, step: TimeSpan.FromMinutes(1));
        // Failures at 09:00 … 09:04; now 09:05.

        LoginLockState locked = await stateAsync("ayse@demokurum-a.test");
        Assert.True(locked.IsLocked);
        Assert.Equal(_start.AddMinutes(15), locked.LockedUntil);

        _clock.SetUtcNow(_start.AddMinutes(15).AddTicks(-1));
        Assert.True((await stateAsync("ayse@demokurum-a.test")).IsLocked);

        _clock.SetUtcNow(_start.AddMinutes(15));
        Assert.False((await stateAsync("ayse@demokurum-a.test")).IsLocked);
    }

    [Fact]
    public async Task FailuresSpreadBeyondTheWindow_DoNotLock()
    {
        // 09:00, 09:04, 09:08, 09:12, 09:16 — at 09:16 only four fall inside the last 15 minutes.
        await failAsync("ayse@demokurum-a.test", 4, step: TimeSpan.FromMinutes(4));
        await failAsync("ayse@demokurum-a.test", 1);

        Assert.False((await stateAsync("ayse@demokurum-a.test")).IsLocked);
    }

    [Fact]
    public async Task UnregisteredEmail_IsLockedTheSameWay()
    {
        // The throttle never looks the user up: registered or not, the rule is identical.
        await failAsync("kimse-yok@nowhere.test", 5);

        LoginLockState state = await stateAsync("kimse-yok@nowhere.test");
        Assert.True(state.IsLocked);
        Assert.Equal(_start.AddMinutes(15), state.LockedUntil);
    }

    [Fact]
    public async Task CaseAndWhitespaceVariants_ShareOneCounter()
    {
        await failAsync("ayse@demokurum-a.test", 2);
        await failAsync("AYSE@DEMOKURUM-A.TEST", 2);
        await failAsync("  Ayse@DemoKurum-A.test ", 1);

        Assert.True((await stateAsync("ayse@demokurum-a.test")).IsLocked);
        Assert.True((await stateAsync("AYSE@demokurum-a.TEST")).IsLocked);
    }

    [Fact]
    public async Task TurkishCulture_DoesNotSplitTheCounter()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            await failAsync("info@firma.test", 3);
            await failAsync("INFO@FIRMA.TEST", 2);

            Assert.True((await stateAsync("info@firma.test")).IsLocked);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public async Task OtherEmail_IsNotAffected()
    {
        await failAsync("ayse@demokurum-a.test", 5);

        Assert.False((await stateAsync("mehmet@demokurum-a.test")).IsLocked);
    }

    [Fact]
    public async Task Success_ResetsTheCounter()
    {
        await failAsync("ayse@demokurum-a.test", 4);
        await _throttle.ResetAsync("AYSE@demokurum-a.test", TestContext.Current.CancellationToken);
        await failAsync("ayse@demokurum-a.test", 4);

        Assert.False((await stateAsync("ayse@demokurum-a.test")).IsLocked);
    }

    private sealed class InMemoryLoginAttemptRepository : ILoginAttemptRepository
    {
        private readonly List<(string Email, DateTimeOffset At)> _failures = [];

        public Task<IReadOnlyList<DateTimeOffset>> GetFailuresSinceAsync(
            string normalizedEmail,
            DateTimeOffset since,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult<IReadOnlyList<DateTimeOffset>>(
                _failures.Where(f => f.Email == normalizedEmail && f.At > since).Select(f => f.At).OrderBy(a => a).ToList()
            );

        public Task AddFailureAsync(
            string normalizedEmail,
            DateTimeOffset attemptedAt,
            CancellationToken cancellationToken = default
        )
        {
            _failures.Add((normalizedEmail, attemptedAt));
            return Task.CompletedTask;
        }

        public Task DeleteFailuresUntilAsync(
            string normalizedEmail,
            DateTimeOffset before,
            CancellationToken cancellationToken = default
        )
        {
            _failures.RemoveAll(f => f.Email == normalizedEmail && f.At <= before);
            return Task.CompletedTask;
        }

        public Task DeleteAllFailuresAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        {
            _failures.RemoveAll(f => f.Email == normalizedEmail);
            return Task.CompletedTask;
        }
    }
}
