using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.UnitTests.Fixtures
{
    public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
