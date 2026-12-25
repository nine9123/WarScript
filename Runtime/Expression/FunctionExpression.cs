#nullable enable

using System.Collections.Generic;

namespace WarScript.Expression
{
    public class FunctionExpression : IPositionedExpression
    {
        public string Name { get; private set; }
        public List<IExpression> ArgumentExpression { get; private set; }

        /// <inheritdoc cref="IPositionedExpression"/>
        public int Line { get; internal set; }

        /// <inheritdoc cref="IPositionedExpression"/>
        public int Column { get; internal set; }

        /// <summary>
        /// For <c>f(a: 1, b: 2)</c> (and <c>obj.m(a: 1)</c>): the name token
        /// of each argument, in the order of <see cref="ArgumentExpression"/>
        /// (source order). The compiler matches them to the called
        /// function's parameters (<c>Compiler.CallArguments</c>), since the
        /// function may be defined below the call. Null for positional
        /// arguments.
        /// </summary>
        internal List<Token.Token>? ArgumentNames { get; set; }

        public FunctionExpression(WarScriptLanguage script, string name, List<IExpression> argumentExpression)
        {
            Name = name;
            ArgumentExpression = argumentExpression;
        }
    }
}
