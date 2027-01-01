using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using WarScript;
using WarScript.Bytecode;
using WarScript.Context.Definition;
using WarScript.Exception;

namespace Tests
{
    /// <summary>
    /// <c>override fun</c> (PROP-12, LANGUAGE.md section 8): a function that
    /// replaces one of a file its own file imports, with the same rules for
    /// every file whether it is source or bytecode, and the name
    /// <c>original</c>, reserved for calling the replaced function.
    /// </summary>
    [TestFixture]
    public class OverrideTests
    {
        private const string Lib = "fun price(item) return 10 end\nfun describe(item) return item + \" \" + price(item) end";

        private static Dictionary<string, string> Files(params string[] pathsAndSources)
        {
            var files = new Dictionary<string, string>();
            for (int i = 0; i < pathsAndSources.Length; i += 2) files[pathsAndSources[i]] = pathsAndSources[i + 1];
            return files;
        }

        /// <summary>A script "main" whose imports in <paramref name="bytecode"/> come as bytecode, the others from <paramref name="files"/>.</summary>
        private static WarScriptLanguage Instance(string source, Dictionary<string, string> files, List<string> output,
            Dictionary<string, byte[]> bytecode = null)
        {
            return new WarScriptLanguage("main", source, path => files.TryGetValue(path, out var s) ? s : null,
                (_, m) => output?.Add(m),
                path => bytecode != null && bytecode.TryGetValue(path, out var b) ? b : null) { LogUnhandledErrors = false };
        }

        private static byte[] Save(WarScriptLanguage script)
        {
            var stream = new MemoryStream();
            script.SaveBytecode(stream);
            return stream.ToArray();
        }

        /// <summary>The bytecode of a file, built against the source files <paramref name="files"/>.</summary>
        private static byte[] Build(string source, Dictionary<string, string> files) => Save(Instance(source, files, null));

        /// <summary>
        /// Runs <paramref name="main"/> with every combination of source and
        /// bytecode for it and each of its imports, and checks the output.
        /// </summary>
        private static void AssertRuns(string main, Dictionary<string, string> files, params string[] expected)
        {
            var paths = new List<string>(files.Keys);
            for (int mask = 0; mask < 1 << (paths.Count + 1); mask++)
            {
                var combination = "main: " + ((mask & 1) != 0 ? "bytecode" : "source");
                var bytecode = new Dictionary<string, byte[]>();
                for (int i = 0; i < paths.Count; i++)
                {
                    var compiled = (mask & (2 << i)) != 0;
                    if (compiled) bytecode[paths[i]] = Build(files[paths[i]], files);
                    combination += ", " + paths[i] + ": " + (compiled ? "bytecode" : "source");
                }
                var output = new List<string>();
                var script = Instance((mask & 1) != 0 ? "" : main, files, output, bytecode);
                if ((mask & 1) != 0) script.LoadBytecode(new MemoryStream(Build(main, files)));
                var result = script.Run();
                Assert.IsTrue(result.IsOk, combination + ": " + result.Error);
                Assert.AreEqual(expected, output, combination);
            }
        }

        private static CompileDiagnostic Error(string main, Dictionary<string, string> files, Dictionary<string, byte[]> bytecode = null)
        {
            var result = Instance(main, files, null, bytecode).Compile();
            Assert.IsFalse(result.Success, main);
            Assert.AreEqual(1, result.Diagnostics.Count, string.Join("\n", result.Diagnostics));
            return result.Diagnostics[0];
        }

        private static void AssertError(string main, Dictionary<string, string> files, string message, int line, int column, string file = "main")
        {
            var error = Error(main, files);
            Assert.AreEqual(message, error.Message);
            Assert.AreEqual(file, error.ScriptName);
            Assert.AreEqual(line, error.Line);
            Assert.AreEqual(column, error.Column);
        }

        // ── Replacing ──

        [Test]
        public void Override_OfADirectImport() => AssertRuns(
            "import \"lib\"\noverride fun price(item) return 7 end\nprint describe(\"bow\")\nprint price(1)",
            Files("lib", Lib), "bow 7", "7");

        [Test]
        public void Override_OfAnImportsImport() => AssertRuns(
            "import \"mid\"\noverride fun price(item) return 7 end\nprint describe(\"bow\")",
            Files("lib", Lib, "mid", "import \"lib\"\nprint describe(\"mid\")"), "mid 7", "bow 7");

        [Test]
        public void Override_OfAnOverride() => AssertRuns(
            "import \"mid\"\noverride fun price(item, count = 3) return 7 * count end\nprint describe(\"bow\")",
            Files("lib", Lib, "mid", "import \"lib\"\noverride fun price(item, count = 2) return 8 * count end"), "bow 21");

        [TestCase("import \"a\"\nimport \"b\"\n")]
        [TestCase("import \"b\"\nimport \"a\"\n")]
        public void Override_OfASharedImport_IsRunByItsOtherImporter(string imports) => AssertRuns(
            imports + "print from_b()",
            Files("lib", Lib,
                "a", "import \"lib\"\noverride fun price(item) return 7 end",
                "b", "import \"lib\"\nfun from_b() return price(item: 1) end"), "7");

        // ── Errors, from source ──

        [Test]
        public void AFunctionThatIsNoOverride_IsADuplicate_AndTheErrorSuggestsOverride()
        {
            const string message = "Function 'price' with 1 argument is already defined in 'lib' at line 1; write 'override fun price' to replace it";
            AssertError("import \"lib\"\nfun price(item) return 7 end", Files("lib", Lib), message, 2, 5);
            AssertError("import \"mod\"", Files("lib", Lib, "mod", "import \"lib\"\n\nfun price(item, n = 1) return 7 end"), message, 3, 5, "mod");
        }

        // It would not take every number of arguments, or its parameters differ.
        [TestCase("fun f(a, b = 1) return 1 end", "fun f(a) return 1 end")]
        [TestCase("fun f(a) return 1 end", "fun f(b) return 1 end")]
        public void AFunctionThatCouldNotReplace_GetsNoSuggestion(string lib, string function) =>
            AssertError("import \"lib\"\n" + function, Files("lib", lib), "Function 'f' with 1 argument is already defined in 'lib' at line 1", 2, 5);

        [TestCase("")]
        [TestCase("override ")]
        public void ADuplicateBetweenFilesNotImportingOneAnother_IsAnError(string modifier) =>
            AssertError("import \"a\"\nimport \"b\"",
                Files("lib", Lib, "a", "import \"lib\"\noverride fun price(item) return 1 end", "b", "import \"lib\"\n" + modifier + "fun price(item) return 2 end"),
                "Function 'price' with 1 argument is already defined in 'a' at line 2", 2, 5 + modifier.Length, "b");

        [Test]
        public void ADuplicateInOneFile_IsAnError()
        {
            AssertError("fun f() return 1 end\noverride fun f() return 2 end", Files(),
                "Function 'f' with 0 arguments is already defined at line 1", 2, 14);
            AssertError("import \"lib\"\noverride fun price(item) return 1 end\noverride fun price(item) return 2 end", Files("lib", Lib),
                "Function 'price' with 1 argument is already defined at line 2", 3, 14);
        }

        [Test]
        public void AnOverrideOfNothing_IsAnError()
        {
            AssertError("override fun f() return 1 end", Files(),
                "Function 'f' overrides nothing: no file imported here defines a function 'f' taking 0 arguments", 1, 14);
            AssertError("import \"lib\"\noverride fun price(item, n, m = 1) return 1 end", Files("lib", Lib),
                "Function 'price' overrides nothing: no file imported here defines a function 'price' taking 2 to 3 arguments", 2, 14);
        }

        [Test]
        public void AnOverrideShadowingANative_IsAnError()
        {
            var script = Instance("override fun twice(a) return a end", Files(), null);
            script.GlobalDefinitionScope.AddFunction(new NativeFunctionDefinition(
                new FunctionDetails("twice", new List<string> { "a" }), args => args[0], "", ""));
            var result = script.Compile();
            Assert.AreEqual(1, result.Diagnostics.Count);
            Assert.AreEqual("Function 'twice' with 1 argument shadows a native function", result.Diagnostics[0].Message);
            Assert.AreEqual(14, result.Diagnostics[0].Column);
        }

        [TestCase("class C\n    override fun price(item) return 1 end\nend", 2, 5, "a method")]
        [TestCase("fun g()\n    override fun price(item) return 1 end\nend", 2, 5, "a function inside a block or a body")]
        [TestCase("if true\n    override fun price(item) return 1 end\nend", 2, 5, "a function inside a block or a body")]
        [TestCase("g = fun()\n    override fun price(item) return 1 end\nend", 2, 5, "a function inside a block or a body")]
        [TestCase("override class C end", 1, 1, "a class")]
        [TestCase("override enum E A end", 1, 1, "an enum")]
        public void Override_AnywhereButOnATopLevelFunction_IsAnError(string source, int line, int column, string what) =>
            AssertError("import \"lib\"\n" + source, Files("lib", Lib),
                "'override' is allowed only on a top-level function, not on " + what, line + 1, column);

        [TestCase("price(items)", "its parameters must start with (item)")]
        [TestCase("price(count, item = 1)", "its parameters must start with (item)")]
        [TestCase("swap(b, a)", "its parameters must start with (a, b)")]
        // Both apply: the number of arguments is reported.
        [TestCase("opt(b)", "it must also take 1 to 2 arguments")]
        [TestCase("opt(b, a)", "it must also take 1 to 2 arguments")]
        [TestCase("price(items = 1, b = 2, c = 3)", "its parameters must start with (item)")]
        public void AnOverrideThatCannotReplace_IsAnError_ThoughNothingCallsItByName(string function, string message)
        {
            var name = function.Substring(0, function.IndexOf('('));
            var line = name == "price" ? 1 : name == "swap" ? 2 : 3;
            var lib = "fun price(item) return 1 end\nfun swap(a, b) return 1 end\nfun opt(a, b = 1) return 1 end";
            AssertError("import \"lib\"\noverride fun " + function + " return 1 end", Files("lib", lib),
                "Function '" + name + "' cannot replace the one in 'lib' at line " + line + ": " + message, 2, 14);
        }

        [Test]
        public void AnOverrideThatCannotReplaceEveryFunctionItOverlaps_ReplacesNone()
        {
            var script = Instance("", Files(), null);
            var importer = new DefinitionScope(script, null);
            var lib = new DefinitionScope(script, importer);
            importer.AddImport(lib);
            var declared = new DeclaredDefinitions();
            foreach (var parameters in new[] { new List<string> { "a" }, new List<string> { "x", "b" } })
            {
                var function = new FunctionDefinition(new FunctionDetails("f", parameters), null, null);
                lib.AddFunction(function);
                Assert.IsNull(declared.AddFunction(function.Details, false, "lib", parameters.Count, lib));
            }

            Assert.AreEqual("Function 'f' cannot replace the one in 'lib' at line 2: its parameters must start with (x, b)",
                declared.AddFunction(new FunctionDetails("f", new List<string> { "a", "b" }, 1), true, "main", 1, importer));
            Assert.AreEqual(2, lib.Functions.Count);
        }

        [Test]
        public void TheNumberOfArguments_IsReportedBeforeTheParameterNames_OfAnyReplacedFunction() =>
            AssertError("import \"lib\"\noverride fun f(z, b = 1) return 1 end",
                Files("lib", "fun f(a) return 1 end\nfun f(p, q, r = 1) return 1 end"),
                "Function 'f' cannot replace the one in 'lib' at line 2: it must also take 2 to 3 arguments", 2, 14);

        // ── Named arguments ──

        [TestCase("fun call() return sub(b: 1, a: 5) end")]
        [TestCase("class C\n    fun m() return sub(b: 1, a: 5) end\nend\nfun call() return new C().m() end")]
        public void SwappedParameters_AreAnError_WhetherTheCallerIsSourceOrBytecode(string caller)
        {
            // The caller is the replaced function's file, or another that imports it.
            const string sub = "fun sub(a, b) return a - b end\n";
            const string main = "override fun sub(b, a) return b - a end\nprint call()";
            const string message = "Function 'sub' cannot replace the one in 'lib'";
            foreach (var files in new[] { Files("lib", sub + caller), Files("lib", sub, "caller", "import \"lib\"\n" + caller) })
            {
                var source = (files.ContainsKey("caller") ? "import \"caller\"\n" : "import \"lib\"\n") + main;
                AssertError(source, files, message + " at line 1: its parameters must start with (a, b)", 2, 14);

                var bytecode = new Dictionary<string, byte[]>();
                foreach (var f in files) bytecode[f.Key] = Build(f.Value, files);
                var error = Error(source, files, bytecode);
                Assert.AreEqual(message + ": its parameters must start with (a, b)", error.Message);
                Assert.AreEqual("main", error.ScriptName);
                Assert.AreEqual(2, error.Line);
            }
        }

        // The named calls are at the top level, in a function (whose callee may
        // be a method) and in a method, compiled before the override is known.
        [Test]
        public void AnAddedOptionalParameter_KeepsNamedAndPositionalCallsWorking() => AssertRuns(
            "import \"lib\"\noverride fun price(item, count = 4) return item + count end\nprint price(item: \"m\")\nprint price(count: 1, item: \"m\")",
            Files("lib",
                "fun price(item) return item end\n" +
                "print price(item: \"t\")\nprint price(\"t\")\n" +
                "fun f() return price(item: \"f\") + price(\"f\") end\nprint f()\n" +
                "class C\n    fun m() return price(item: \"c\") + price(\"c\") end\nend\nc = new C()\nprint c.m()"),
            "t4", "t4", "f4f4", "c4c4", "m4", "m1");

        [Test]
        public void AnOmittedNamedArgument_TakesTheReplacementsDefault() => AssertRuns(
            "import \"lib\"\noverride fun price(item, count = 5) return item + count end",
            Files("lib", "fun price(item, count = 1) return item + count end\nfun f() return price(item: \"f\") + price(\"f\") end\nprint price(item: \"t\")\nprint f()"),
            "t5", "f5f5");

        // The importer's own functions are not known yet when an
        // import is compiled, whether the importer is source or bytecode: they
        // neither take the named call (a function of fewer parameters) ...
        [Test]
        public void ANamedCallInAnImport_IsNotMatchedToAFunctionOfItsImporter() => AssertRuns(
            "import \"mid\"\nprint g()",
            Files("lib", "fun f(p, q) return \"lib {p} {q}\" end\nfun g() return f(p: 7) end",
                "mid", "import \"lib\"\nfun f(p = 1) return \"mid \" + p end\nprint g()"),
            "lib 7 null", "lib 7 null");

        // ... nor make it ambiguous (a function of more parameters).
        [Test]
        public void ANamedCallInAnImport_IsNotAmbiguousWithAFunctionOfItsImporter() => AssertRuns(
            "import \"lib\"\nfun f(p, q, r) return \"main\" end\nprint g()",
            Files("lib", "fun f(p, q) return \"lib {p} {q}\" end\nfun g() return f(p: 7) end"),
            "lib 7 null");

        [Test]
        public void AMethodWithOtherParameters_StillMakesANamedCallAmbiguous()
        {
            // Only a top-level function may have more parameters than the one
            // the names were matched to.
            var error = Error("import \"lib\"\nclass C\n    fun price(item, count = 1) return 1 end\nend",
                Files("lib", "fun price(item) return 1 end\nfun f() return price(item: 1) end"));
            StringAssert.Contains("Function 'price' is ambiguous", error.Message);
            Assert.AreEqual("lib", error.ScriptName);
        }

        // ── Errors, from bytecode: the import changed since the importer was built ──

        private static IEnumerable<TestCaseData> ChangedImports()
        {
            yield return new TestCaseData("fun own() return 1 end", "", "fun own() return 2 end",
                "Function 'own' with 0 arguments is already defined in 'lib'{0}; write 'override fun own' to replace it");
            yield return new TestCaseData("override fun f(a) return 1 end", "fun f(a) return 2 end", "",
                "Function 'f' overrides nothing: no file imported here defines a function 'f' taking 1 argument");
            yield return new TestCaseData("override fun f(a) return 1 end", "fun f(a) return 2 end", "fun f(a, b = 1) return 2 end",
                "Function 'f' cannot replace the one in 'lib'{0}: it must also take 1 to 2 arguments");
            yield return new TestCaseData("override fun f(a, b) return 1 end", "fun f(a, b) return 2 end", "fun f(b, a) return 2 end",
                "Function 'f' cannot replace the one in 'lib'{0}: its parameters must start with (b, a)");
        }

        [TestCaseSource(nameof(ChangedImports))]
        public void Bytecode_FollowsTheRulesOfSource(string importer, string before, string after, string message)
        {
            importer = "import \"lib\"\n" + importer;
            var built = Build(importer, Files("lib", before));
            var files = Files("lib", after);
            foreach (var libBytecode in new[] { false, true })
            {
                var bytecode = new Dictionary<string, byte[]> { ["mod"] = built };
                if (libBytecode) bytecode["lib"] = Build(after, files);
                var expected = message.Replace("{0}", libBytecode ? "" : " at line 1");

                // As an import: at the importing statement.
                var error = Error("\nimport \"mod\"", files, bytecode);
                Assert.AreEqual("Cannot import 'mod': " + expected, error.Message);
                Assert.AreEqual("main", error.ScriptName);
                Assert.AreEqual(2, error.Line);

                // Loaded: the instance is unchanged.
                var output = new List<string>();
                var script = Instance("import \"old\"\nconst KEEP = 1\nfun own() return \"old\" end\nprint own() + from_old()",
                    Files("lib", after, "old", "fun from_old() return KEEP end"), output, bytecode);
                Assert.IsTrue(script.Compile().Success);
                var saved = Save(script);
                var e = Assert.Throws<InvalidDataException>(() => script.LoadBytecode(new MemoryStream(built)));
                Assert.AreEqual(expected, e.Message);
                Assert.AreEqual("main", ((SyntaxException)e.InnerException).ScriptName);
                CollectionAssert.AreEqual(saved, Save(script));
                Assert.IsNull(script.GetFunction("f", 1));
                Assert.IsTrue(script.Run().IsOk);
                Assert.AreEqual(new[] { "old1" }, output);
            }
        }

        [Test]
        public void SaveLoadSave_WritesTheSameBytes_WithTheOverrideFlag()
        {
            var files = Files("lib", Lib);
            var bytes = Build("import \"lib\"\nfun plain(a, b = 1) return a end\noverride fun price(item) return 7 end\nprint describe(\"x\")", files);
            var loaded = Instance("", files, null);
            loaded.LoadBytecode(new MemoryStream(bytes));
            CollectionAssert.AreEqual(bytes, Save(loaded));
            Assert.IsTrue(loaded.Run().IsOk);
            CollectionAssert.AreEqual(bytes, Save(loaded));
            Assert.IsTrue(loaded.GetFunction("price", 1).Definition.IsOverride);
            Assert.IsFalse(loaded.GetFunction("plain", 1).Definition.IsOverride);
        }

        [Test]
        public void Bytecode_WithAnOverrideItCannotHave_IsRejected()
        {
            // Nothing the compiler writes: an override in a file without imports, and a method.
            var script = Instance("fun f() return 1 end\nclass C\n    fun m() return 1 end\nend", Files(), null);
            Assert.IsTrue(script.Compile().Success);
            var f = script.GetFunction("f", 0);
            f.Definition.IsOverride = true;
            var e = Assert.Throws<InvalidDataException>(() => Instance("", Files(), null).LoadBytecode(new MemoryStream(Save(script))));
            StringAssert.Contains("Function 'f' overrides nothing", e.Message);

            f.Definition.IsOverride = false;
            script.Definitions.GetClass("C").GetDefinitionScope().GetFunction("m", 0).IsOverride = true;
            e = Assert.Throws<InvalidDataException>(() => Instance("", Files(), null).LoadBytecode(new MemoryStream(Save(script))));
            StringAssert.Contains("Method 'm' is marked as an override", e.Message);
        }

        // ── original ──

        [TestCase("fun original() return 1 end", 1, 5)]
        [TestCase("class C\n    fun original() return 1 end\nend", 2, 9)]
        [TestCase("class original end", 1, 7)]
        [TestCase("enum original A end", 1, 6)]
        [TestCase("enum E original end", 1, 8)]
        [TestCase("fun f(a, original = 1) return 1 end", 1, 10)]
        [TestCase("g = fun(original) return 1 end", 1, 9)]
        [TestCase("class C(original) end", 1, 9)]
        [TestCase("original = 1", 1, 1)]
        [TestCase("x = (original = 1)", 1, 6)]
        [TestCase("fun f()\n    original = 1\nend", 2, 5)]
        [TestCase("class C\n    original = 1\nend", 2, 5)]
        [TestCase("class C\n    @original = 1\nend", 2, 5)]
        [TestCase("const original = 1", 1, 7)]
        [TestCase("loop original in 0..1\nend", 1, 6)]
        [TestCase("begin\nrescue original\nend", 2, 8)]
        [TestCase("fun f()\n    global original\nend", 2, 12)]
        public void Original_IsReserved(string source, int line, int column) =>
            AssertError(source, Files(), "'original' is a reserved name: nothing can be declared with it", line, column);
    }
}
