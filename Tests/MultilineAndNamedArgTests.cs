using System.Collections.Generic;
using NUnit.Framework;
using WarScript;

namespace Tests
{
    /// <summary>
    /// Tests for multiline function calls and named arguments.
    ///
    /// Multiline calls: arguments inside [ ] can span multiple lines.
    /// Named args:      arguments can be supplied as  name: value  pairs in any order,
    ///                  matched by the compiler to the parameter order of the called function.
    /// </summary>
    [TestFixture]
    public class MultilineAndNamedArgTests
    {
        // ─────────────────────────────────────────────────────────────
        // Helpers
        // ─────────────────────────────────────────────────────────────

        private static List<string> Run(string source)
        {
            var (_, output) = TestHelper.Run("test", source);
            return output;
        }

        // ─────────────────────────────────────────────────────────────
        // Multiline calls
        // ─────────────────────────────────────────────────────────────

        [Test]
        public void Multiline_TwoArgs_SpanTwoLines()
        {
            var src = @"
fun add(a, b)
  return a + b
end
result = add(
  10,
  20
)
print result";
            Assert.AreEqual(new[] { "30" }, Run(src));
        }

        [Test]
        public void Multiline_FiveArgs_SpanFiveLines()
        {
            var src = @"
fun sum5(a, b, c, d, e)
  return a + b + c + d + e
end
result = sum5(
  1,
  2,
  3,
  4,
  5
)
print result";
            Assert.AreEqual(new[] { "15" }, Run(src));
        }

        [Test]
        public void Multiline_TrailingComma_Accepted()
        {
            var src = @"
fun sum3(a, b, c)
  return a + b + c
end
result = sum3(
  10,
  20,
  30,
)
print result";
            Assert.AreEqual(new[] { "60" }, Run(src));
        }

        [Test]
        public void Multiline_SingleLine_StillWorks()
        {
            var src = @"
fun add(a, b)
  return a + b
end
print add(3, 4)";
            Assert.AreEqual(new[] { "7" }, Run(src));
        }

        [Test]
        public void Multiline_ExpressionArgs()
        {
            var src = @"
fun sum3(a, b, c)
  return a + b + c
end
x = 5
y = 3
result = sum3(
  x * 2,
  y + 1,
  10
)
print result";
            // 10 + 4 + 10 = 24
            Assert.AreEqual(new[] { "24" }, Run(src));
        }

        [Test]
        public void Multiline_NestedCallsAsArgs()
        {
            var src = @"
fun add(a, b)
  return a + b
end
result = add(
  add(1, 2),
  add(3, 4)
)
print result";
            Assert.AreEqual(new[] { "10" }, Run(src));
        }

        [Test]
        public void Multiline_StringArgs()
        {
            var src = @"
fun greet(name, greeting)
  return greeting + "" "" + name
end
msg = greet(
  ""World"",
  ""Hello""
)
print msg";
            Assert.AreEqual(new[] { "Hello World" }, Run(src));
        }

        [Test]
        public void Multiline_ClassInstantiation()
        {
            var src = @"
class Point(x, y)
end
p = new Point(
  10,
  20
)
print p.x
print p.y";
            Assert.AreEqual(new[] { "10", "20" }, Run(src));
        }

        [Test]
        public void Multiline_FileBasedScript()
        {
            var (_, output) = TestHelper.RunFile("test_multiline_calls.ws");
            Assert.AreEqual(new[]
            {
                "30",   // single-line add[10,20]
                "30",   // multiline add
                "6",    // sum3 multiline
                "15",   // sum5 multiline
                "60",   // sum3 trailing comma
                "24",   // expression args (5*2 + 3+1 + 10)
                "10",   // nested calls
                "Hello World" // string args
            }, output);
        }

        // ─────────────────────────────────────────────────────────────
        // Named arguments
        // ─────────────────────────────────────────────────────────────

        [Test]
        public void Named_InDeclaredOrder_SameAsPositional()
        {
            var src = @"
fun add(a, b)
  return a + b
end
print add(a: 10, b: 20)";
            Assert.AreEqual(new[] { "30" }, Run(src));
        }

        [Test]
        public void Named_ReorderedArgs_CorrectResult()
        {
            var src = @"
fun sub(a, b)
  return a - b
end
# named in reverse order, result should still be a-b = 10-3 = 7
print sub(b: 3, a: 10)";
            Assert.AreEqual(new[] { "7" }, Run(src));
        }

        [Test]
        public void Named_FourArgs_AllOrders_Match()
        {
            var src = @"
fun describe(name, health, damage, speed)
  return name + "" hp="" + health + "" dmg="" + damage + "" spd="" + speed
end
r1 = describe(""Orc"", 100, 25, 3)
r2 = describe(name: ""Orc"", health: 100, damage: 25, speed: 3)
r3 = describe(speed: 3, damage: 25, health: 100, name: ""Orc"")
print r1
print r2
print r3";
            Assert.AreEqual(new[] {
                "Orc hp=100 dmg=25 spd=3",
                "Orc hp=100 dmg=25 spd=3",
                "Orc hp=100 dmg=25 spd=3",
            }, Run(src));
        }

        [Test]
        public void Named_Multiline_WithTrailingComma()
        {
            var src = @"
fun spawn(type, x, y)
  return ""spawned "" + type + "" at "" + x + "","" + y
end
r = spawn(
  type: ""Archer"",
  x: 5,
  y: 10,
)
print r";
            Assert.AreEqual(new[] { "spawned Archer at 5,10" }, Run(src));
        }

        [Test]
        public void Named_OrderMatters_ArithmeticAsymmetric()
        {
            // calc[a, b, c] = a - b * c
            // All three call styles must give the same 4
            var src = @"
fun calc(a, b, c)
  return a - b * c
end
r1 = calc(10, 2, 3)
r2 = calc(a: 10, b: 2, c: 3)
r3 = calc(c: 3, a: 10, b: 2)
print r1
print r2
print r3";
            Assert.AreEqual(new[] { "4", "4", "4" }, Run(src));
        }

        [Test]
        public void Named_WithExpressionValues()
        {
            var src = @"
fun add(a, b)
  return a + b
end
base = 10
result = add(b: base * 2, a: base + 1)
print result";
            // a = 11, b = 20 → 31
            Assert.AreEqual(new[] { "31" }, Run(src));
        }

        [Test]
        public void Named_FileBasedScript()
        {
            var (_, output) = TestHelper.RunFile("test_named_args.ws");
            // r1 positional, r2 named-in-order, r3 named-reordered, r4 multiline,
            // r5 multiline-reordered, r6 with expressions, r7/r8/r9 asymmetric
            Assert.AreEqual(new[]
            {
                "Orc hp=100 dmg=25 spd=3",
                "Orc hp=100 dmg=25 spd=3",
                "Orc hp=100 dmg=25 spd=3",
                "Goblin hp=40 dmg=10 spd=6",
                "Goblin hp=40 dmg=10 spd=6",
                "spawned Archer at 20,15",
                "4",
                "4",
                "4",
            }, output);
        }

        // ─────────────────────────────────────────────────────────────
        // Edge cases
        // ─────────────────────────────────────────────────────────────

        [Test]
        public void Multiline_NoArgs_EmptyBrackets()
        {
            var src = @"
fun hello()
  return ""hi""
end
print hello()";
            Assert.AreEqual(new[] { "hi" }, Run(src));
        }

        [Test]
        public void Multiline_CommentOnArgLine_Ignored()
        {
            var src = @"
fun add(a, b)
  return a + b
end
result = add(
  10, # first arg
  20  # second arg
)
print result";
            Assert.AreEqual(new[] { "30" }, Run(src));
        }

        [Test]
        public void Named_SingleArg()
        {
            var src = @"
fun double(x)
  return x * 2
end
print double(x: 7)";
            Assert.AreEqual(new[] { "14" }, Run(src));
        }

        [Test]
        public void Multiline_InsideCondition()
        {
            var src = @"
fun add(a, b)
  return a + b
end
if add(
  3,
  4
) == 7
  print ""yes""
end";
            Assert.AreEqual(new[] { "yes" }, Run(src));
        }

        [Test]
        public void Multiline_InsideLoop()
        {
            var src = @"
fun inc(x)
  return x + 1
end
total = 0
loop i in 1..4
  total = total + inc(
    i
  )
end
print total";
            // inc[1]+inc[2]+inc[3] = 2+3+4 = 9  (range 1..4 is exclusive upper: 1,2,3)
            Assert.AreEqual(new[] { "9" }, Run(src));
        }

        // ─────────────────────────────────────────────────────────────
        // Named constructor arguments (goldens: language/named_constructor_*.ws)
        // ─────────────────────────────────────────────────────────────

        private static CompileResult Compile(string source, string lib = null)
        {
            var script = new WarScriptLanguage("main", source, path => path == "lib" ? lib : null, (s, msg) => { });
            script.LogUnhandledErrors = false;
            return script.Compile();
        }

        [Test]
        public void NamedConstructorArgument_UnknownName_IsACompileError_AtTheName()
        {
            var result = Compile(
                "class Unit(team, hp)\n" +
                "end\n" +
                "u = new Unit(hp: 1, health: 2)\n");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("Class 'Unit' has no parameter 'health'", result.Diagnostics[0].Message);
            Assert.AreEqual(3, result.Diagnostics[0].Line);
            Assert.AreEqual(21, result.Diagnostics[0].Column, "at the argument's name");
        }

        [Test]
        public void NamedConstructorArguments_OfAnUnknownClass_AreTheUndefinedClassError()
        {
            var result = Compile("u = new Nope(hp: 1)\n");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("Class 'Nope' is not defined", result.Diagnostics[0].Message);
        }

        [Test]
        public void NamedConstructorArguments_OfAnUnknownNestedClass_AreACompileError()
        {
            var result = Compile(
                "class Outer()\n" +
                "end\n" +
                "o = new Outer\n" +
                "p = o.new Nope(hp: 1)\n");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("named arguments need a class known at compile time", result.Diagnostics[0].Message);
            Assert.AreEqual(4, result.Diagnostics[0].Line);
        }

        [Test]
        public void NamedConstructorArguments_OfAmbiguousNestedClasses_AreACompileError()
        {
            var result = Compile(
                "class A()\n" +
                "  class Part(x, y)\n" +
                "  end\n" +
                "end\n" +
                "class B()\n" +
                "  class Part(y, x)\n" +
                "  end\n" +
                "end\n" +
                "a = new A\n" +
                "p = a.new Part(x: 1, y: 2)\n");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Class 'Part' is ambiguous", result.Diagnostics[0].Message);
        }

        [Test]
        public void NamedConstructorArguments_MatchingNestedClasses_AreAccepted()
        {
            var src = @"
class A()
  class Part(x, y)
  end
end
class B()
  class Part(x, y)
  end
end
a = new A
p = a.new Part(y: 2, x: 1)
print p.x + "","" + p.y";
            Assert.AreEqual(new[] { "1,2" }, Run(src));
        }

        [Test]
        public void NamedConstructorArguments_InAMethod_MatchTheClassNestedInItsClass()
        {
            // The VM finds the nested C(b, a) from the method's class, not the
            // top-level C(a, b): the names must be matched against that one.
            var src = @"
class C(a, b)
end
class A()
  class C(b, a)
  end
  fun make()
    return new C(a: 1, b: 2)
  end
end
c = (new A()).make()
print c.a + "","" + c.b";
            Assert.AreEqual(new[] { "1,2" }, Run(src));
        }

        [Test]
        public void NamedConstructorArguments_InAFunction_WithAShadowingNestedClass_AreACompileError()
        {
            // A function's 'new' runs with its caller's definitions: called
            // from a method of A it would create A's nested C.
            var result = Compile(
                "class C(a, b)\n" +
                "end\n" +
                "class A()\n" +
                "  class C(b, a)\n" +
                "  end\n" +
                "end\n" +
                "fun make()\n" +
                "  return new C(a: 1, b: 2)\n" +
                "end\n");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Class 'C' is ambiguous", result.Diagnostics[0].Message);
        }

        [Test]
        public void NamedNestedConstructorArguments_WithATopLevelClassOfOtherParameters_AreACompileError()
        {
            var result = Compile(
                "class Part(x, y)\n" +
                "end\n" +
                "class A()\n" +
                "  class Part(y, x)\n" +
                "  end\n" +
                "end\n" +
                "a = new A\n" +
                "p = a.new Part(x: 1, y: 2)\n");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Class 'Part' is ambiguous", result.Diagnostics[0].Message);
        }

        [Test]
        public void NamedConstructorArguments_InAnImport_OfAClassOfItsImporter_AreACompileError()
        {
            // The import is compiled before the importer's class is known;
            // the arguments used to be passed in the order written.
            var result = Compile(
                "import \"lib\"\n" +
                "class Unit(team, hp)\n" +
                "end\n",
                "fun make()\n" +
                "  return new Unit(hp: 5, team: \"Red\")\n" +
                "end\n");

            Assert.IsFalse(result.Success);
            Assert.AreEqual(1, result.Diagnostics.Count);
            StringAssert.Contains("Class 'Unit' is defined in a file compiled after this one", result.Diagnostics[0].Message);
            Assert.AreEqual("lib", result.Diagnostics[0].ScriptName);
            Assert.AreEqual(2, result.Diagnostics[0].Line);
            Assert.AreEqual(14, result.Diagnostics[0].Column, "at the class name");
        }

        [Test]
        public void NamedConstructorArguments_InAnImport_WithAShadowingNestedClassInItsImporter_AreACompileError()
        {
            var result = Compile(
                "import \"lib\"\n" +
                "class A()\n" +
                "  class C(b, a)\n" +
                "  end\n" +
                "  fun go()\n" +
                "    return make()\n" +
                "  end\n" +
                "end\n",
                "class C(a, b)\n" +
                "end\n" +
                "fun make()\n" +
                "  return new C(a: 1, b: 2)\n" +
                "end\n");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Class 'C' is ambiguous", result.Diagnostics[0].Message);
            Assert.AreEqual("lib", result.Diagnostics[0].ScriptName);
        }

        [Test]
        public void NamedNestedConstructorArguments_WithAnImportedNestedClassOfOtherParameters_AreACompileError()
        {
            var result = Compile(
                "import \"lib\"\n" +
                "class A()\n" +
                "  class Part(x, y)\n" +
                "  end\n" +
                "end\n" +
                "b = new B\n" +
                "p = b.new Part(x: 1, y: 2)\n",
                "class B()\n" +
                "  class Part(y, x)\n" +
                "  end\n" +
                "end\n");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Class 'Part' is ambiguous", result.Diagnostics[0].Message);
        }

        [Test]
        public void NamedNestedConstructorArguments_OfAnImportedNestedClass_AreAccepted()
        {
            var output = new System.Collections.Generic.List<string>();
            var script = new WarScriptLanguage("main",
                "import \"lib\"\nb = new B\np = b.new Part(x: 1, y: 2)\nprint \"{p.x},{p.y}\"\n",
                path => "class B()\n  class Part(y, x)\n  end\nend\n",
                (s, msg) => output.Add(msg));

            var result = script.Run();

            Assert.IsTrue(result.IsOk, result.ToString());
            Assert.AreEqual(new[] { "1,2" }, output);
        }

        [Test]
        public void NamedConstructorArguments_AtTheTopLevel_MatchTheTopLevelClass()
        {
            var src = @"
class C(a, b)
end
class A()
  class C(b, a)
  end
end
c = new C(b: 2, a: 1)
print c.a + "","" + c.b";
            Assert.AreEqual(new[] { "1,2" }, Run(src));
        }
    
        // ─────────────────────────────────────────────────────────────
        // Named call arguments, matched by the compiler
        // (goldens: language/named_arguments_below.ws, named_argument_unknown_below.ws)
        // ─────────────────────────────────────────────────────────────

        [Test]
        public void NamedArguments_ToAFunctionDefinedBelow_AreMatchedByName()
        {
            var src = @"
print sub(b: 1, a: 10)
fun sub(a, b)
  return a - b
end";
            Assert.AreEqual(new[] { "9" }, Run(src));
        }

        [Test]
        public void NamedArguments_UnknownName_IsACompileError_AtTheName()
        {
            var result = Compile(
                "x = sub(a: 1, c: 2)\n" +
                "fun sub(a, b)\n" +
                "  return a - b\n" +
                "end\n");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("Function 'sub' has no parameter 'c'", result.Diagnostics[0].Message);
            Assert.AreEqual(1, result.Diagnostics[0].Line);
            Assert.AreEqual(15, result.Diagnostics[0].Column, "at the argument's name");
        }

        [Test]
        public void NamedArguments_ToAnUndefinedFunction_AreACompileError()
        {
            var result = Compile("x = nope(a: 1)\n");

            Assert.IsFalse(result.Success);
            StringAssert.StartsWith("Function 'nope' is not defined", result.Diagnostics[0].Message);
            Assert.AreEqual(1, result.Diagnostics[0].Line);
            Assert.AreEqual(5, result.Diagnostics[0].Column, "at the function's name");
        }

        [Test]
        public void NamedArguments_ToAFunctionValue_AreACompileError()
        {
            // A lambda in a variable has no parameter names at compile time:
            // before, the arguments were passed in the order written.
            var result = Compile(
                "g = fun(a, b) return a - b end\n" +
                "x = g(b: 1, a: 10)\n");
            Assert.IsFalse(result.Success);
            StringAssert.StartsWith("Function 'g' is not defined", result.Diagnostics[0].Message);

            result = Compile(
                "fun apply(f)\n" +
                "  return f(b: 1, a: 10)\n" +
                "end\n");
            Assert.IsFalse(result.Success);
            StringAssert.Contains("'f' is a local variable", result.Diagnostics[0].Message);
        }

        [Test]
        public void NamedArguments_InAMethod_MatchTheMethodItsClassFinds()
        {
            // The VM finds the method mk(b, a) from the method's class, not
            // the top-level mk(a, b).
            var src = @"
fun mk(a, b)
  return ""top""
end
class A()
  fun run()
    return mk(a: 1, b: 2)
  end
  fun mk(b, a)
    return ""{a},{b}""
  end
end
print (new A()).run()";
            Assert.AreEqual(new[] { "1,2" }, Run(src));
        }

        [Test]
        public void NamedArguments_InAFunction_WithAShadowingMethod_AreACompileError()
        {
            // A function's call runs with its caller's definitions: called
            // from a method of A it would run A's mk.
            var result = Compile(
                "fun mk(a, b)\n" +
                "  return 0\n" +
                "end\n" +
                "class A()\n" +
                "  fun mk(b, a)\n" +
                "    return 1\n" +
                "  end\n" +
                "end\n" +
                "fun make()\n" +
                "  return mk(a: 1, b: 2)\n" +
                "end\n");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Function 'mk' is ambiguous", result.Diagnostics[0].Message);
        }

        [Test]
        public void NamedArguments_InAMethod_WhenTheWholeParameterListFindsAnotherFunction_AreACompileError()
        {
            // f(a: 1) finds the top-level f(a, b = 0) at 1 argument, but the
            // call passes both parameters, and at 2 arguments the method's
            // class finds its own f(p, q): before, that ran with p = 1.
            var result = Compile(
                "fun f(a, b = 0)\n" +
                "  return 0\n" +
                "end\n" +
                "class C()\n" +
                "  fun f(p, q)\n" +
                "    return 1\n" +
                "  end\n" +
                "  fun go()\n" +
                "    return f(a: 1)\n" +
                "  end\n" +
                "end\n");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Function 'f' is ambiguous", result.Diagnostics[0].Message);
            Assert.AreEqual(9, result.Diagnostics[0].Line);
        }

        [Test]
        public void NamedArguments_AmbiguousInATailCall_AreReportedAtTheFunctionName()
        {
            var result = Compile(
                "class A()\n" +
                "  fun mk(b, a)\n" +
                "  end\n" +
                "end\n" +
                "fun mk(a, b)\n" +
                "end\n" +
                "fun make()\n" +
                "  return mk(a: 1, b: 2)\n" +
                "end\n");

            Assert.IsFalse(result.Success);
            Assert.AreEqual(1, result.Diagnostics.Count);
            StringAssert.Contains("Function 'mk' is ambiguous", result.Diagnostics[0].Message);
            Assert.AreEqual(8, result.Diagnostics[0].Line);
            Assert.AreEqual(10, result.Diagnostics[0].Column);
        }

        [Test]
        public void NamedArguments_InAFunction_MatchedToAMethodOfAnImport()
        {
            // make() called from a method of the import's class runs its mk.
            var output = new System.Collections.Generic.List<string>();
            var script = new WarScriptLanguage("main",
                "import \"lib\"\n" +
                "fun make()\n" +
                "  return mk(b: 2, a: 1)\n" +
                "end\n" +
                "print new A().go()\n",
                path => "class A()\n  fun mk(a, b)\n    return \"{a},{b}\"\n  end\n  fun go()\n    return make()\n  end\nend\n",
                (s, msg) => output.Add(msg));

            var result = script.Run();

            Assert.IsTrue(result.IsOk, result.ToString());
            Assert.AreEqual(new[] { "1,2" }, output);
        }

        [Test]
        public void NamedMethodArguments_AreMatchedByName_WithTheClassBelow()
        {
            var src = @"
fun use(p)
  return p.move(dy: 2, dx: 1)
end
print use(new P())
class P()
  fun move(dx, dy)
    return ""{dx},{dy}""
  end
end";
            Assert.AreEqual(new[] { "1,2" }, Run(src));
        }

        [Test]
        public void NamedMethodArguments_WithMethodsOfOtherParameters_AreACompileError()
        {
            var result = Compile(
                "class P()\n" +
                "  fun move(dx, dy)\n" +
                "  end\n" +
                "end\n" +
                "class Q()\n" +
                "  fun move(dy, dx)\n" +
                "  end\n" +
                "end\n" +
                "p = new P()\n" +
                "p.move(dx: 1, dy: 2)\n");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Method 'move' is ambiguous", result.Diagnostics[0].Message);
        }

        [Test]
        public void NamedMethodArguments_OfAnUnknownMethod_AreACompileError()
        {
            var result = Compile(
                "class P()\n" +
                "end\n" +
                "p = new P()\n" +
                "p.move(dx: 1)\n");

            Assert.IsFalse(result.Success);
            StringAssert.StartsWith("Method 'move' is not defined", result.Diagnostics[0].Message);
        }

        [Test]
        public void NamedArguments_InAnImport_WithAShadowingMethodInItsImporter_AreACompileError()
        {
            // make() called from A.go runs A's mk(b, a): before, that got the
            // values swapped.
            var result = Compile(
                "import \"lib\"\n" +
                "class A()\n" +
                "  fun mk(b, a)\n" +
                "    return 1\n" +
                "  end\n" +
                "  fun go()\n" +
                "    return make()\n" +
                "  end\n" +
                "end\n",
                "fun mk(a, b)\n" +
                "  return 0\n" +
                "end\n" +
                "fun make()\n" +
                "  return mk(a: 1, b: 2)\n" +
                "end\n");

            Assert.IsFalse(result.Success);
            Assert.AreEqual(1, result.Diagnostics.Count);
            StringAssert.Contains("Function 'mk' is ambiguous", result.Diagnostics[0].Message);
            Assert.AreEqual("lib", result.Diagnostics[0].ScriptName);
            Assert.AreEqual(5, result.Diagnostics[0].Line);
            Assert.AreEqual(10, result.Diagnostics[0].Column, "at the function's name");
        }

        [Test]
        public void NamedArguments_InAFunction_WithAShadowingMethodInAnImport_AreACompileError()
        {
            // The import's class finds the importer's make() at run time.
            var result = Compile(
                "import \"lib\"\n" +
                "fun mk(a, b)\n" +
                "  return 0\n" +
                "end\n" +
                "fun make()\n" +
                "  x = mk(a: 1, b: 2)\n" +
                "  return x\n" +
                "end\n",
                "class A()\n" +
                "  fun mk(b, a)\n" +
                "    return 1\n" +
                "  end\n" +
                "  fun go()\n" +
                "    return make()\n" +
                "  end\n" +
                "end\n");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Function 'mk' is ambiguous", result.Diagnostics[0].Message);
            Assert.AreEqual("main", result.Diagnostics[0].ScriptName);
            Assert.AreEqual(6, result.Diagnostics[0].Line);
        }

        [Test]
        public void NamedArguments_InAnImport_MatchedToAMethod_WithAFunctionInItsImporter_AreACompileError()
        {
            // Only A's method is known when the import is compiled, but
            // make() called at the top level runs the importer's mk(a, b).
            var result = Compile(
                "import \"lib\"\n" +
                "fun mk(a, b)\n" +
                "  return 0\n" +
                "end\n" +
                "x = make()\n",
                "class A()\n" +
                "  fun mk(b, a)\n" +
                "    return 1\n" +
                "  end\n" +
                "end\n" +
                "fun make()\n" +
                "  return mk(a: 1, b: 2)\n" +
                "end\n");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Function 'mk' is ambiguous", result.Diagnostics[0].Message);
            Assert.AreEqual("lib", result.Diagnostics[0].ScriptName);
        }

        [Test]
        public void NamedMethodArguments_InAnImport_WithAMethodOfOtherParametersInItsImporter_AreACompileError()
        {
            // "lib" imports the file defining P, so the call can be matched
            // there; the importer's Q is only known later.
            var script = new WarScriptLanguage("main",
                "import \"lib\"\n" +
                "class Q()\n" +
                "  fun move(dy, dx)\n" +
                "    return 1\n" +
                "  end\n" +
                "end\n" +
                "x = use(new Q())\n",
                path => path == "lib"
                    ? "import \"p\"\nfun use(o)\n  return o.move(dx: 1, dy: 2)\nend\n"
                    : "class P()\n  fun move(dx, dy)\n    return 0\n  end\nend\n",
                (s, msg) => { });

            var result = script.Compile();

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Method 'move' is ambiguous", result.Diagnostics[0].Message);
            Assert.AreEqual("lib", result.Diagnostics[0].ScriptName);
            Assert.AreEqual(3, result.Diagnostics[0].Line);
        }

        [Test]
        public void NamedMethodArguments_InAnImport_WithMethodsOfOtherParametersInThatImport_AreACompileError()
        {
            var result = Compile(
                "import \"lib\"\n",
                "class P()\n" +
                "  fun move(dx, dy)\n" +
                "  end\n" +
                "end\n" +
                "class Q()\n" +
                "  fun move(dy, dx)\n" +
                "  end\n" +
                "end\n" +
                "p = new P()\n" +
                "p.move(dx: 1, dy: 2)\n");

            Assert.IsFalse(result.Success);
            Assert.AreEqual(1, result.Diagnostics.Count);
            StringAssert.Contains("Method 'move' is ambiguous", result.Diagnostics[0].Message);
            Assert.AreEqual("lib", result.Diagnostics[0].ScriptName);
            Assert.AreEqual(10, result.Diagnostics[0].Line);
        }

        [Test]
        public void NamedMethodArguments_InAnImport_LoadedAgainWithOtherParameters_MatchTheNewMethod()
        {
            // LoadBytecode compiles the import while the instance still holds
            // the definitions it is about to replace: those don't count.
            var parameters = "dx, dy";
            string Lib(string path) =>
                "class P()\n  fun move(" + parameters + ")\n    return \"{dx},{dy}\"\n  end\nend\n" +
                "fun use(p)\n  return p.move(dy: 2, dx: 1)\nend\n";
            var compiled = new WarScriptLanguage("main", "import \"lib\"\nprint use(new P())\n", Lib, (s, msg) => { });
            var stream = new System.IO.MemoryStream();
            compiled.SaveBytecode(stream);

            var output = new System.Collections.Generic.List<string>();
            var script = new WarScriptLanguage("main", "", Lib, (s, msg) => output.Add(msg));
            foreach (var order in new[] { "dx, dy", "dy, dx" })
            {
                parameters = order;
                stream.Position = 0;
                script.LoadBytecode(stream);
                var result = script.Run();
                Assert.IsTrue(result.IsOk, result.ToString());
            }

            Assert.AreEqual(new[] { "1,2", "1,2" }, output);
        }

        [Test]
        public void NamedArguments_AcrossFiles_ThatCannotBeMismatched_AreAccepted()
        {
            // The importer's methods named mk take the same parameters or
            // another number of arguments, and a method's own call finds its
            // class's mk, whatever other classes declare.
            var output = new System.Collections.Generic.List<string>();
            var script = new WarScriptLanguage("main",
                "import \"lib\"\n" +
                "class A()\n" +
                "  fun mk(a, b)\n" +
                "    return \"A {a},{b}\"\n" +
                "  end\n" +
                "  fun go()\n" +
                "    return make()\n" +
                "  end\n" +
                "end\n" +
                "class B()\n" +
                "  fun mk(x)\n" +
                "    return x\n" +
                "  end\n" +
                "  fun one()\n" +
                "    return mk(x: 3)\n" +
                "  end\n" +
                "end\n" +
                "print make()\n" +
                "print (new A()).go()\n" +
                "print (new B()).one()\n",
                path => "fun mk(a, b)\n  return \"lib {a},{b}\"\nend\nfun make()\n  return mk(b: 2, a: 1)\nend\n",
                (s, msg) => output.Add(msg));

            var result = script.Run();

            Assert.IsTrue(result.IsOk, result.ToString());
            Assert.AreEqual(new[] { "lib 1,2", "A 1,2", "3" }, output);
        }
    }
}
