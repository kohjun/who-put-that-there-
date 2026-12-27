using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

namespace WhoPutThatThere.Tools
{
    // Unity 내장 NUnit으로 비엔진 테스트만 실행한다. 실제 씬 검사는 Unity Test Runner에서 수행한다.
    internal static class LogicTestRunner
    {
        public static int Main()
        {
            var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
            var settings = new Dictionary<string, object> { ["NumberOfTestWorkers"] = 0 };
            runner.Load(Assembly.GetExecutingAssembly(), settings);
            var result = runner.Run(TestListener.NULL, TestFilter.Empty);
            Report(result);
            Console.WriteLine($"통과 {result.PassCount}건, 실패 {result.FailCount}건, 건너뜀 {result.SkipCount}건");
            return result.PassCount > 0 && result.ResultState.Status == TestStatus.Passed && result.SkipCount == 0 ? 0 : 1;
        }

        private static void Report(ITestResult result)
        {
            if (result.ResultState.Status == TestStatus.Passed) return;
            Console.Error.WriteLine($"{result.FullName}\n{result.Message}\n{result.StackTrace}");
            foreach (var child in result.Children) Report(child);
        }
    }
}
