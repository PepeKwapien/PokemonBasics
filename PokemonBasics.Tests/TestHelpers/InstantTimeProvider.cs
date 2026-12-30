using System;
using System.Collections.Generic;
using System.Threading;

namespace PokemonBasics.Tests.TestHelpers
{
    // Ends every pause at once and remembers how long it should have been
    public class InstantTimeProvider : TimeProvider
    {
        public static readonly DateTimeOffset Now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

        public List<TimeSpan> Pauses { get; } = new();

        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            lock (Pauses)
            {
                Pauses.Add(dueTime);
            }

            return new Timer(callback, state, TimeSpan.Zero, period);
        }
    }
}
