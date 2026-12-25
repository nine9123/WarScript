using FixMath;
using NUnit.Framework;
using WarScript;
using WarScript.Expression.Value;
using WarScript.Native;

namespace Tests
{
    /// <summary>
    /// <c>ScriptRunner</c> hands on the results of the entries it makes:
    /// <c>Initialize</c> that of <c>Run</c>, <c>CallDynamic</c> that of the
    /// call, with a missing function as a successful no-op.
    /// </summary>
    [TestFixture]
    public class ScriptRunnerTests
    {
        private class Runner : ScriptRunner
        {
            public readonly ScriptResult Initialized;

            public Runner(string source) : base("main", source)
            {
                Script.LogUnhandledErrors = false;
                Initialized = Initialize();
            }
        }

        [Test]
        public void Initialize_ReturnsOk()
        {
            Assert.AreEqual(ScriptStatus.Ok, new Runner("x = 1\n").Initialized.Status);
        }

        [Test]
        public void Initialize_ReturnsTheRuntimeError()
        {
            var result = new Runner("x = 1\ny = x / 0\n").Initialized;

            Assert.AreEqual(ScriptStatus.Error, result.Status);
            Assert.AreEqual(ScriptErrorKind.DivisionByZero, result.Error.Kind);
            Assert.AreEqual(2, result.Error.Line);
        }

        [Test]
        public void Initialize_ReturnsTheCompileError()
        {
            var result = new Runner("x = (1\n").Initialized;

            Assert.AreEqual(ScriptStatus.Error, result.Status);
            Assert.AreEqual(ScriptErrorKind.CompileError, result.Error.Kind);
        }

        [Test]
        public void CallDynamic_ReturnsTheValue()
        {
            var runner = new Runner("fun add(a, b)\n    return a + b\nend\n");

            var result = runner.CallDynamic("add", WarValue.FromNumeric(F64.FromInt(2)), WarValue.FromNumeric(F64.FromInt(3)));

            Assert.AreEqual(ScriptStatus.Ok, result.Status, result.ToString());
            Assert.AreEqual(F64.FromInt(5), result.Value.Numeric);
        }

        [Test]
        public void CallDynamic_ReturnsTheErrorThenHalted()
        {
            var runner = new Runner("fun fail()\n    raise \"boom\"\nend\n");

            var failed = runner.CallDynamic("fail");
            var halted = runner.CallDynamic("fail");

            Assert.AreEqual(ScriptStatus.Error, failed.Status);
            Assert.AreEqual("boom", failed.Error.Message);
            Assert.AreEqual(ScriptStatus.Halted, halted.Status);
        }

        [Test]
        public void CallDynamic_MissingFunction_IsASuccessfulNoOp()
        {
            var runner = new Runner("fun on_hit(a)\n    return a\nend\n");

            foreach (var result in new[] { runner.CallDynamic("on_death"), runner.CallDynamic("on_hit") })
            {
                Assert.AreEqual(ScriptStatus.Ok, result.Status, result.ToString());
                Assert.IsTrue(result.Value.IsNull);
            }
            Assert.IsFalse(runner.Script.IsHalted);
        }

        [Test]
        public void CallDynamic_AfterAFailedCompile_IsHalted_NotAMissingFunction()
        {
            var runner = new Runner("fun tick()\nend\nx = (1\n");

            foreach (var result in new[] { runner.CallDynamic("tick"), runner.CallDynamic("abs", WarValue.FromNumeric(F64.FromInt(-4))) })
            {
                Assert.AreEqual(ScriptStatus.Halted, result.Status, result.ToString());
                Assert.AreEqual(ScriptErrorKind.CompileError, result.Error.Kind);
            }
        }

        [Test]
        public void CallDynamic_Native_ReturnsItsValue()
        {
            var result = new Runner("").CallDynamic("abs", WarValue.FromNumeric(F64.FromInt(-4)));

            Assert.AreEqual(ScriptStatus.Ok, result.Status, result.ToString());
            Assert.AreEqual(F64.FromInt(4), result.Value.Numeric);
        }
    }
}
