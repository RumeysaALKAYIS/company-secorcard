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
            // An attempt that is evaluated and whose password is wrong: its record stays as the failure.
            Assert.False((await _throttle.RegisterAttemptAsync(email, TestContext.Current.CancellationToken)).IsLocked);
            if (step is not null)
                _clock.Advance(step.Value);
        }
    }

    /// <summary>The verdict for the next attempt, registered the way every login registers it before the password is checked.</summary>
    private Task<LoginLockState> stateAsync(string email) =>
        _throttle.RegisterAttemptAsync(email, TestContext.Current.CancellationToken);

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

    /// <summary>Review 1 H-1: an attempt refused as locked is not evaluated and leaves no record, so it never extends the lock.</summary>
    [Fact]
    public async Task RefusedAttempts_LeaveNoRecord()
    {
        await failAsync("ayse@demokurum-a.test", 5);

        for (int i = 0; i < 3; i++)
            Assert.True((await stateAsync("ayse@demokurum-a.test")).IsLocked);

        Assert.Equal(5, _attempts.Count("ayse@demokurum-a.test"));
    }

    /// <summary>
    /// Review 1 H-1: the attempt is recorded before the verdict and counted with it, so the k-th
    /// recorded attempt sees at least k — the sixth is refused while no result of the first five is
    /// known yet (they may still be verifying their passwords).
    /// </summary>
    [Fact]
    public async Task SixthRecordedAttempt_IsRefused_BeforeAnyResultIsKnown()
    {
        for (int i = 0; i < 5; i++)
            Assert.False((await stateAsync("ayse@demokurum-a.test")).IsLocked);

        LoginLockState sixth = await stateAsync("ayse@demokurum-a.test");

        Assert.True(sixth.IsLocked);
        Assert.Equal(_start.AddMinutes(15), sixth.LockedUntil);
    }

    /// <summary>Review 1 L-5: attempts outside the window are removed for every email, so random emails do not pile up.</summary>
    [Fact]
    public async Task RegisteringAnAttempt_RemovesExpiredAttemptsOfEveryEmail()
    {
        await failAsync("kimse-1@nowhere.test", 2);
        await failAsync("kimse-2@nowhere.test", 1);
        _clock.Advance(LoginThrottle.Window);

        await failAsync("ayse@demokurum-a.test", 1);

        Assert.Equal(0, _attempts.Count("kimse-1@nowhere.test"));
        Assert.Equal(0, _attempts.Count("kimse-2@nowhere.test"));
        Assert.Equal(1, _attempts.Count("ayse@demokurum-a.test"));
    }

    private sealed class InMemoryLoginAttemptRepository : ILoginAttemptRepository
    {
        private readonly List<(Guid Id, string Email, DateTimeOffset At)> _attempts = [];

        public int Count(string email) => _attempts.Count(a => a.Email == Domain.Entities.User.NormalizeEmail(email));

        public Task<Guid> AddAttemptAsync(
            string normalizedEmail,
            DateTimeOffset attemptedAt,
            CancellationToken cancellationToken = default
        )
        {
            Guid id = Guid.CreateVersion7(attemptedAt);
            _attempts.Add((id, normalizedEmail, attemptedAt));
            return Task.FromResult(id);
        }

        public Task<IReadOnlyList<DateTimeOffset>> GetAttemptsSinceAsync(
            string normalizedEmail,
            DateTimeOffset since,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult<IReadOnlyList<DateTimeOffset>>(
                _attempts.Where(a => a.Email == normalizedEmail && a.At > since).Select(a => a.At).OrderBy(a => a).ToList()
            );

        public Task DeleteAttemptAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _attempts.RemoveAll(a => a.Id == id);
            return Task.CompletedTask;
        }

        public Task DeleteAttemptsUntilAsync(DateTimeOffset before, CancellationToken cancellationToken = default)
        {
            _attempts.RemoveAll(a => a.At <= before);
            return Task.CompletedTask;
        }

        public Task DeleteAllAttemptsAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        {
            _attempts.RemoveAll(a => a.Email == normalizedEmail);
            return Task.CompletedTask;
        }
    }
}
