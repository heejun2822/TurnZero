using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TurnZero.Tests;

int failed = 0;
int total = 0;

List<object> fixtures = new List<object>
{
    new TurnZero.Tests.LocalBattleTests(),
    new TurnZero.Tests.SpecificationTests(),
    new TurnZero.Tests.BattleBotTests()
};

#if TURNZERO_PROTOTYPE_TESTS
fixtures.Insert(0, new BattleTests());
#endif

foreach (object fixture in fixtures)
{
    foreach (MethodInfo test in fixture.GetType().GetMethods().Where(m => m.GetCustomAttribute<TestAttribute>() != null))
    {
        total++;

        try
        {
            test.Invoke(fixture, null);
            Console.WriteLine($"PASS {test.Name}");
        }
        catch (TargetInvocationException exception)
        {
            failed++;
            Console.WriteLine($"FAIL {test.Name}: {exception.InnerException}");
        }
    }
}

Console.WriteLine($"{total - failed}/{total} checks passed.");
return failed == 0 ? 0 : 1;
