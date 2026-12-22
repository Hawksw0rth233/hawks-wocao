using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Hawks.WoCao
{
    internal static class Mask
    {
        private static readonly Regex Tag = new Regex(
            @"\G</?(?:#(?:[a-f0-9]{3,8})|b|i|u|s|color|size|alpha|mark|font|material|align|voffset|indent|line-indent|line-height|width|margin|margin-left|margin-right|cspace|mspace|nobr|sub|sup|smallcaps|uppercase|lowercase|allcaps|style|link|sprite|br|rotate|pos|space|page|gradient|noparse)(?=[\s=/>])[^<>\r\n]*>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        internal static string Apply(string text, bool rich)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var result = new StringBuilder(text.Length + 1);
            bool odd = false;
            int pairEnd = 0;
            for (int i = 0; i < text.Length;)
            {
                char c = text[i];
                if (rich && c == '<')
                {
                    var tag = Tag.Match(text, i);
                    if (tag.Success)
                    {
                        if (string.Equals(tag.Value, "<br>", StringComparison.OrdinalIgnoreCase))
                        {
                            if (odd) result.Insert(pairEnd, '槽');
                            odd = false;
                        }
                        if (!tag.Value.StartsWith("<space=", StringComparison.OrdinalIgnoreCase))
                            result.Append(tag.Value);
                        i += tag.Length;
                        continue;
                    }
                }
                if (c == '\n' || c == '\r' || c == '\u2028' || c == '\u2029')
                {
                    if (odd) result.Insert(pairEnd, '槽');
                    odd = false;
                    result.Append(c);
                }
                else if (!char.IsWhiteSpace(c) && !char.IsControl(c) && c != '\u200b' && c != '\ufeff')
                {
                    // Count a surrogate pair or a letter with combining marks once.
                    result.Append(odd ? '槽' : '卧');
                    odd = !odd;
                    pairEnd = result.Length;
                    i += StringInfo.GetNextTextElement(text, i).Length;
                    continue;
                }
                i++;
            }
            if (odd) result.Insert(pairEnd, '槽');
            return result.ToString();
        }
    }
}
