using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RedBullJotForumCaptchaSolver
{
    internal static class Extensions
    {
        internal static string Repeat(this string text, int n)
        {
            ReadOnlySpan<char> textAsSpan = text.AsSpan();
            Span<char> span = new(new char[textAsSpan.Length * n]);
            for(int i = 0; i < n; i++)
            {
                textAsSpan.CopyTo(span.Slice(i * textAsSpan.Length, textAsSpan.Length));
            }

            return span.ToString();
        }
    }
}
