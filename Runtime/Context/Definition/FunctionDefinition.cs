using System.Collections.Generic;
using WarScript.Bytecode;
using WarScript.Statement;

namespace WarScript.Context.Definition
{
    /// <summary>
    /// Definition for a function
    ///
    /// <see cref="StatementParser"/>
    /// </summary>
    public class FunctionDefinition
    {
        /// <summary>
        /// Details for a function
        /// </summary>
        public FunctionDetails Details { get; private set; }
        
        /// <summary>
        /// Statement(s) defined in the function body.
        /// Nulled after bytecode compilation to free AST memory.
        /// </summary>
        public FunctionStatement Statement { get; internal set; }
        
        /// <summary>
        /// Contains nested classes and functions defined in this function
        /// </summary>
        public DefinitionScope DefinitionScope { get; private set; }

        /// <summary>
        /// Bytecode-compiled form of this function (null until compiled).
        /// </summary>
        public CompiledFunction Compiled { get; set; }

        /// <summary>
        /// Whether it was declared <c>override fun</c>: it replaces the
        /// functions it overlaps of the files its own file imports
        /// (<see cref="DeclaredDefinitions.AddFunction"/>). In the bytecode
        /// file since format 15.
        /// </summary>
        internal bool IsOverride;

        public FunctionDefinition(FunctionDetails details, FunctionStatement statement, DefinitionScope definitionScope)
        {
            Details = details;
            Statement = statement;
            DefinitionScope = definitionScope;
        }
        
        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj)) return true;
            if (obj == null || GetType() != obj.GetType()) return false;
            var other = (FunctionDefinition)obj;
            return Details != null ? Details.Equals(other.Details) : other.Details == null;
        }
 
        public override int GetHashCode()
        {
            return Details != null ? Details.GetHashCode() : 0;
        }
    }
}