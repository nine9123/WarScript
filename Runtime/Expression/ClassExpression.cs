#nullable enable

using System.Collections.Generic;

namespace WarScript.Expression
{
    public class ClassExpression : IPositionedExpression
    {
        private readonly string _name;
        private readonly List<IExpression> _propertiesExpressions;

        /// <inheritdoc cref="IPositionedExpression"/>
        public int Line { get; internal set; }

        /// <inheritdoc cref="IPositionedExpression"/>
        public int Column { get; internal set; }

        // Compiler accessors
        internal string ClassName => _name;
        internal List<IExpression> PropertiesExpressions => _propertiesExpressions;

        /// <summary>
        /// For <c>new C(a: 1, b: 2)</c>: the name token of each argument, in
        /// the order of <see cref="PropertiesExpressions"/> (source order).
        /// The compiler matches them to the class's constructor parameters
        /// (<c>Compiler.ConstructorArguments</c>), since the class may be
        /// defined below the <c>new</c>. Null for positional arguments.
        /// </summary>
        internal List<Token.Token>? ArgumentNames { get; set; }

        public ClassExpression(WarScriptLanguage script, string name, List<IExpression> propertiesExpressions)
        {
            _name = name;
            _propertiesExpressions = propertiesExpressions;
        }
    }
}
