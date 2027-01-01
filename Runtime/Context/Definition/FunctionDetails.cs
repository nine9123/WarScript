using System.Collections.Generic;

namespace WarScript.Context.Definition
{
    /// <summary>
    /// Details for a function
    ///
    /// <see cref="FunctionDefinition"/>
    /// </summary>
    public class FunctionDetails
    {
        /// <summary>
        /// Function's name
        /// </summary>
        public string Name { get; private set; }
        
        /// <summary>
        /// Names of the function arguments
        /// </summary>
        public List<string> Arguments { get; private set; }

        /// <summary>
        /// Minimum number of required arguments (i.e. the number of
        /// parameters that do NOT have default values). For a function
        /// with no defaults this equals Arguments.Count.
        ///
        /// Used by DefinitionScope to register the function at every
        /// valid arity from MinArity..Arguments.Count so that callers
        /// can omit trailing defaulted parameters.
        /// </summary>
        public int MinArity { get; private set; }

        public FunctionDetails(string name, List<string> arguments, int minArity = -1)
        {
            Name = name;
            Arguments = arguments;
            MinArity = minArity < 0 ? arguments.Count : minArity;
        }
        
        /// <summary>
        /// Whether the first parameters are all those of
        /// <paramref name="other"/>, in order: the arguments of a call whose
        /// names were matched to that function then reach the same
        /// parameters here.
        /// </summary>
        internal bool StartsWithParametersOf(FunctionDetails other)
        {
            if (other.Arguments.Count > Arguments.Count) return false;
            for (int i = 0; i < other.Arguments.Count; i++)
                if (other.Arguments[i] != Arguments[i]) return false;
            return true;
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj)) return true;
            if (obj == null || GetType() != obj.GetType()) return false;
            var other = (FunctionDetails)obj;
            return Name == other.Name && Arguments.Count == other.Arguments.Count;
        }
 
        public override int GetHashCode()
        {
            unchecked
            {
                var hash = Name != null ? Name.GetHashCode() : 0;
                hash = hash * 397 + Arguments.Count;
                return hash;
            }
        }
    }
}