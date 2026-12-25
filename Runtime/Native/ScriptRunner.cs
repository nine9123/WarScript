#nullable enable

using System.Collections.Generic;
using WarScript.Context.Definition;
using WarScript.Expression.Value;

namespace WarScript.Native
{
    public class ScriptRunner
    {
        public readonly WarScriptLanguage Script;

        protected ScriptRunner(string scriptName, string sourceCode)
        {
            Script = new WarScriptLanguage(
                scriptName,
                sourceCode,
                ImportScript,
                LogPrintMessage,
                ImportScriptBytecode);
        }

        public static ScriptRunner Create(string scriptName, string sourceCode)
        {
            var runner = new ScriptRunner(scriptName, sourceCode);
            runner.Initialize();
            return runner;
        }

        /// <summary>
        /// Registers the natives and runs the top-level code; returns what
        /// <see cref="WarScriptLanguage.Run"/> did. <see cref="Create"/>
        /// returns the runner instead: after it, a failure is
        /// <see cref="WarScriptLanguage.Fault"/> of <see cref="Script"/>.
        /// </summary>
        protected ScriptResult Initialize()
        {
            SetupGlobalScope(Script.GlobalDefinitionScope);
            return Script.Run();
        }

        protected virtual string? ImportScript(string scriptPath)
        {
            return null;
        }

        /// <summary>
        /// Precompiled bytecode for an imported script, or null to have the
        /// VM compile whatever <see cref="ImportScript"/> returns for the same
        /// path — which is what a host that ships no bytecode keeps doing.
        ///
        /// A host that precompiles its scripts should answer here as well as
        /// from <see cref="ImportScript"/>: an import is where most of a
        /// project's script code usually is, and without this the VM lexes,
        /// parses and compiles it at every load however much bytecode the host
        /// ships. The bytes are what <see cref="WarScriptLanguage.SaveBytecode"/>
        /// wrote, and must be of the same script the path resolves to — see
        /// <see cref="WarScriptLanguage.BytecodeResolver"/>.
        /// </summary>
        protected virtual byte[]? ImportScriptBytecode(string scriptPath)
        {
            return null;
        }

        protected virtual void LogPrintMessage(WarScriptLanguage script, string message)
        {
        }

        /// <summary>
        /// Calls the function of this name taking this many arguments and
        /// returns its result. A function that is not defined is an optional
        /// callback the script left out: nothing runs and the result is Ok
        /// with a null value (<see cref="HasFunction"/> tells the two apart).
        /// A halted script answers Halted whatever the name, as every entry
        /// does: one that did not compile has no functions to find.
        /// A native is called directly, so an exception it throws reaches the
        /// caller.
        /// </summary>
        public ScriptResult CallDynamic(string functionName, params WarValue[] arguments)
        {
            if (Script.IsHalted) return Script.HaltedResult();

            var function = Script.GetFunction(functionName, arguments.Length);
            if (function == null) return ScriptResult.Ok(WarValue.Null);

            if (function.Definition is NativeFunctionDefinition nativeFunction)
                return ScriptResult.Ok(nativeFunction.NativeBody(new List<WarValue>(arguments)));

            return Script.Call(function, arguments);
        }

        public bool HasFunction(string functionName, int args)
        {
            return Script.GetFunction(functionName, args) != null;
        }

        protected virtual void SetupGlobalScope(DefinitionScope scope)
        {
            MathLibrary.Register(Script, scope);
            ArrayLibrary.Register(Script, scope);
            UtilityLibrary.Register(Script, scope);
            CoroutineLibrary.Register(Script, scope);
        }
    }
}