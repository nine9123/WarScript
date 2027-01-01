#nullable enable

using System.Collections.Generic;

namespace WarScript.Context.Definition
{
    /// <summary>
    /// Contains structures (classes, functions) defined in a block of code
    ///
    /// <see cref="ClassDefinition"/>
    /// <see cref="FunctionDefinition"/>
    /// <see cref="DefinitionContext"/>
    /// </summary>
    public class DefinitionScope
    {
        /// <summary>
        /// Classes defined in the block: lookup by name
        /// </summary>
        private readonly Dictionary<string, ClassDefinition> _classes;

        /// <summary>
        /// All class definitions in this scope (for compiler iteration).
        /// </summary>
        public IEnumerable<ClassDefinition> ClassDefinitions => _classes.Values;

        /// <summary>
        /// Functions declared in the block
        /// </summary>
        public readonly List<FunctionDefinition> Functions;

        /// <summary>
        /// Function lookup
        /// </summary>
        private readonly Dictionary<(string name, int argCount), FunctionDefinition> _functionIndex;

        /// <summary>
        /// Parent DefinitionScope to access the structures defined in outer blocks of code
        /// </summary>
        private DefinitionScope? _parent;

        /// <summary>The scope this one falls back to, or null.</summary>
        internal DefinitionScope? Parent => _parent;

        /// <summary>
        /// Gives this scope another parent: an import resolved for a module
        /// that is not installed yet (T3.7, <c>LoadBytecode</c>) is resolved
        /// under the loaded module's scope and moved under the instance's
        /// once the load succeeds.
        /// </summary>
        internal void Reparent(DefinitionScope? parent) => _parent = parent;

        private readonly WarScriptLanguage _script;

        /// <summary>
        /// What the parser has defined in this scope, for the duplicate
        /// check (PROP-12): created on the first definition, or shared by
        /// every top-level scope of a module set while <c>Compile</c> parses
        /// it (one namespace, 5.8). Null after <see cref="Clear"/>.
        /// </summary>
        internal DeclaredDefinitions? Declared;

        /// <summary>
        /// The definitions of every file this scope's file imports, directly
        /// or through another import: the ones whose functions it may replace
        /// (<see cref="DeclaredDefinitions.AddFunction"/>). Null when it
        /// imports nothing, and after <see cref="Clear"/>.
        /// </summary>
        private HashSet<DefinitionScope>? _imports;

        /// <summary>Records a resolved import of this scope's file, with the files that one imports.</summary>
        internal void AddImport(DefinitionScope imported)
        {
            _imports ??= new HashSet<DefinitionScope>();
            _imports.Add(imported);
            AddImportsOf(imported);
        }

        /// <summary>Records every file the file of <paramref name="other"/> imports as imported by this scope's file.</summary>
        internal void AddImportsOf(DefinitionScope other)
        {
            if (other._imports != null) (_imports ??= new HashSet<DefinitionScope>()).UnionWith(other._imports);
        }

        /// <summary>Whether this scope's file imports the file of <paramref name="other"/>, directly or not.</summary>
        internal bool Imports(DefinitionScope other) => _imports != null && _imports.Contains(other);

        public DefinitionScope(WarScriptLanguage script, DefinitionScope? parent)
        {
            _script = script;
            _classes = new Dictionary<string, ClassDefinition>();
            Functions = new List<FunctionDefinition>();
            _functionIndex = new Dictionary<(string, int), FunctionDefinition>();
            _parent = parent;
        }

        /// <summary>
        /// Get ClassDefinition from the current block and from outer blocks of code
        /// </summary>
        /// <param name="name">name of the class</param>
        public ClassDefinition? GetClass(string name)
        {
            if (_classes.TryGetValue(name, out var classDefinition))
                return classDefinition;

            return _parent?.GetClass(name);
        }

        /// <summary>The class of that name defined in this scope itself (not its parents), or null.</summary>
        internal ClassDefinition? GetOwnClass(string name)
            => _classes.TryGetValue(name, out var classDefinition) ? classDefinition : null;

        /// <summary>
        /// Add ClassDefinition to the current block
        /// </summary>
        public void AddClass(ClassDefinition classDefinition)
        {
            _classes[classDefinition.ClassDetails.Name] = classDefinition;
        }

        /// <summary>
        /// Get FunctionDefinition from the current block and from outer blocks of code
        /// </summary>
        /// <param name="name">name of the function</param>
        /// <param name="argumentsSize">count of function arguments, useful in case there are multiple functions with the same name but with different length of arguments declared</param>
        /// <returns></returns>
        public FunctionDefinition? GetFunction(string name, int argumentsSize)
        {
            if (_functionIndex.TryGetValue((name, argumentsSize), out var functionDefinition))
                return functionDefinition;

            return _parent?.GetFunction(name, argumentsSize);
        }

        /// <summary>The function a call with that many arguments finds in this scope itself (not its parents), or null.</summary>
        internal FunctionDefinition? GetOwnFunction(string name, int argumentsSize)
            => _functionIndex.TryGetValue((name, argumentsSize), out var functionDefinition) ? functionDefinition : null;

        /// <summary>
        /// Check that DefinitionScope contains the function
        /// </summary>
        /// <param name="name">name of the function</param>
        /// <param name="argumentsSize">amount of function arguments in case there are multiple functions with the same name declared</param>
        /// <returns></returns>
        public bool ContainsFunction(string name, int argumentsSize)
        {
            return GetFunction(name, argumentsSize) != null;
        }

        /// <summary>
        /// Add FunctionDefinition to the current block
        /// </summary>
        public void AddFunction(FunctionDefinition functionDefinition) => AddFunction(functionDefinition, true);

        /// <param name="reportShadowing">
        /// False for a definition copied in from an import
        /// (<see cref="CopyImportedDefinitionsTo"/>): its own file already
        /// reported shadowing a native when it was defined there.
        /// </param>
        private void AddFunction(FunctionDefinition functionDefinition, bool reportShadowing)
        {
            // Check if a native/parent function with the same signature already exists
            if (reportShadowing)
            {
                var existing = _parent?.GetFunction(
                    functionDefinition.Details.Name,
                    functionDefinition.Details.Arguments.Count);

                if (existing is NativeFunctionDefinition)
                    _script.Log($"Shadowing native function '{functionDefinition.Details.Name}'");
            }

            Functions.Add(functionDefinition);
            _script.DefinitionsChanged();
            _functionIndex[(functionDefinition.Details.Name, functionDefinition.Details.Arguments.Count)] = functionDefinition;

            // Register at reduced arities for default parameters.
            // A function `fun f(a, b = 1, c = 2)` with MinArity=1
            // is also reachable as f(a) and f(a, b).
            var details = functionDefinition.Details;
            for (int arity = details.MinArity; arity < details.Arguments.Count; arity++)
            {
                var key = (details.Name, arity);
                if (!_functionIndex.ContainsKey(key))
                    _functionIndex[key] = functionDefinition;
            }
        }

        /// <summary>
        /// Removes this scope's own function of <paramref name="name"/>
        /// reachable with <paramref name="argumentsSize"/> arguments, which an
        /// <c>override fun</c> of a file importing this one replaces: a call from this file then finds
        /// the replacement through the parent scopes, as every other file does.
        /// </summary>
        internal void RemoveFunction(string name, int argumentsSize)
        {
            var function = GetOwnFunction(name, argumentsSize);
            if (function == null) return;
            Functions.RemoveAll(f => ReferenceEquals(f, function));
            for (int arity = function.Details.MinArity; arity <= function.Details.Arguments.Count; arity++)
                if (ReferenceEquals(GetOwnFunction(name, arity), function))
                    _functionIndex.Remove((name, arity));
            _script.DefinitionsChanged();
        }

        /// <summary>
        /// Copy all locally defined functions and classes into the target scope.
        /// Used by import to merge an imported file's definitions into the caller's scope.
        /// </summary>
        public void CopyLocalDefinitionsTo(DefinitionScope target)
        {
            foreach (var classDefinition in _classes.Values)
                target.AddClass(classDefinition);

            foreach (var functionDefinition in Functions)
                target.AddFunction(functionDefinition);
        }

        /// <summary>
        /// The definitions copied in from imported files (T3.7, 5.8: the
        /// module set has one namespace): reachable here like this scope's
        /// own, but not part of the file it holds, so
        /// <see cref="Bytecode.BytecodeSerializer"/> leaves them out and
        /// <see cref="CopyImportedDefinitionsTo"/> does not copy them on.
        /// Null until the first import.
        /// </summary>
        private HashSet<object>? _imported;

        /// <summary>Whether <paramref name="definition"/> was copied in from an imported file.</summary>
        internal bool IsImported(object definition) => _imported != null && _imported.Contains(definition);

        /// <summary>
        /// Copies this scope's own functions and classes (not those it
        /// imported itself) into <paramref name="target"/>, marked there as
        /// imported; one already imported there is not added again. How an
        /// import's definitions join the module set's namespace (T3.7).
        /// </summary>
        internal void CopyImportedDefinitionsTo(DefinitionScope target)
        {
            target._imported ??= new HashSet<object>(StateHash.ReferenceComparer.Instance);
            foreach (var classDefinition in _classes.Values)
                if (!IsImported(classDefinition) && target._imported.Add(classDefinition))
                    target.AddClass(classDefinition);

            foreach (var functionDefinition in Functions)
                if (!IsImported(functionDefinition) && target._imported.Add(functionDefinition))
                    target.AddFunction(functionDefinition, false);
        }

        /// <summary>
        /// Remove all locally defined functions and classes.
        /// Used by hot reload to clear old definitions before re-parsing.
        /// Native functions (in the parent scope) are unaffected.
        /// </summary>
        public void Clear()
        {
            _classes.Clear();
            Functions.Clear();
            _functionIndex.Clear();
            _imported = null;
            _imports = null;
            Declared = null;
            _script.DefinitionsChanged();
        }
    }

    /// <summary>
    /// The functions and classes the parser has defined in a namespace
    /// (a definition scope, or the top level of a module set), with where,
    /// so that a second definition of the same function name and arity, or
    /// of the same class name, is a compile error naming the first (PROP-12).
    /// Only an <c>override fun</c> may define a function again, one of a
    /// file its own file imports: it replaces that one in the whole module set.
    /// </summary>
    internal sealed class DeclaredDefinitions
    {
        private readonly Dictionary<string, List<(FunctionDetails Details, string? File, int Line, DefinitionScope Scope)>> _functions = new();
        private readonly Dictionary<string, (string? File, int Line)> _classes = new();

        /// <summary>
        /// Records the function <paramref name="function"/>, or returns the
        /// message of the error that keeps it from being defined (and
        /// changes nothing). <paramref name="file"/> is the file being
        /// parsed, left out of the message when the other definition is there
        /// too; <paramref name="scope"/> is what the function is defined in.
        /// <para>
        /// A function that is not an override (<paramref name="isOverride"/>)
        /// may overlap no other: the same name, reachable with the same
        /// number of arguments. An override must overlap at least one, and
        /// only functions of files its own file imports, which it replaces
        /// (removes from their scopes). The calls written for a replaced
        /// function reach the override, so it must take every number of
        /// arguments that one does, and its parameters must start with that
        /// one's: a named call, whose names the compiler turned into
        /// positions (in bytecode nothing else is left of them), then passes
        /// each argument to the parameter it was written for.
        /// </para>
        /// </summary>
        public string? AddFunction(FunctionDetails function, bool isOverride, string? file, int line, DefinitionScope scope)
        {
            var name = function.Name;
            if (!_functions.TryGetValue(name, out var defined))
                _functions[name] = defined = new List<(FunctionDetails, string?, int, DefinitionScope)>();

            var overlapping = defined.FindAll(d =>
                d.Details.MinArity <= function.Arguments.Count && function.MinArity <= d.Details.Arguments.Count);

            // Every check comes before the first removal.
            foreach (var d in overlapping)
                if (!scope.Imports(d.Scope))
                    return AlreadyDefined(d);
            if (!isOverride)
            {
                if (overlapping.Count > 0)
                    return AlreadyDefined(overlapping[0])
                        + (overlapping.TrueForAll(d => TakesArgumentsOf(d.Details) && function.StartsWithParametersOf(d.Details))
                            ? $"; write 'override fun {name}' to replace it"
                            : "");
            }
            else
            {
                if (overlapping.Count == 0)
                    return $"Function '{name}' overrides nothing: no file imported here defines a function '{name}' taking "
                        + Arguments(function.MinArity, function.Arguments.Count);
                foreach (var d in overlapping)
                    if (!TakesArgumentsOf(d.Details))
                        return $"{CannotReplace(d)}: it must also take {Arguments(d.Details.MinArity, d.Details.Arguments.Count)}";
                foreach (var d in overlapping)
                    if (!function.StartsWithParametersOf(d.Details))
                        return $"{CannotReplace(d)}: its parameters must start with ({string.Join(", ", d.Details.Arguments)})";

                foreach (var d in overlapping)
                {
                    d.Scope.RemoveFunction(name, d.Details.Arguments.Count);
                    defined.Remove(d);
                }
            }
            defined.Add((function, file, line, scope));
            return null;

            string AlreadyDefined((FunctionDetails Details, string? File, int Line, DefinitionScope Scope) d)
            {
                var arity = System.Math.Max(d.Details.MinArity, function.MinArity);
                return $"Function '{name}' with {Arguments(arity, arity)} is already defined{Where(d.File, d.Line, file)}";
            }

            string CannotReplace((FunctionDetails Details, string? File, int Line, DefinitionScope Scope) d) =>
                $"Function '{name}' cannot replace the one{Where(d.File, d.Line, file)}";

            bool TakesArgumentsOf(FunctionDetails replaced) =>
                function.MinArity <= replaced.MinArity && replaced.Arguments.Count <= function.Arguments.Count;
        }

        /// <summary><c>1 argument</c>, <c>2 arguments</c>, <c>1 to 2 arguments</c>.</summary>
        private static string Arguments(int min, int max) => min == max
            ? System.FormattableString.Invariant($"{min} argument{(min == 1 ? "" : "s")}")
            : System.FormattableString.Invariant($"{min} to {max} arguments");

        /// <summary>Records a class, or returns the message for the first definition of its name.</summary>
        public string? AddClass(string name, string? file, int line)
        {
            if (_classes.TryGetValue(name, out var d))
                return $"Class '{name}' is already defined{Where(d.File, d.Line, file)}";
            _classes[name] = (file, line);
            return null;
        }

        private static string Where(string? definedIn, int line, string? parsing)
        {
            var at = line > 0 ? " at line " + line.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
            return definedIn == parsing ? at : $" in '{definedIn}'{at}";
        }
    }
}
