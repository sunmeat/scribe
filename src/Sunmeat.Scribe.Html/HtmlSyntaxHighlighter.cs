using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Sunmeat.Scribe;

internal static class HtmlSyntaxHighlighter
{
    private static readonly Regex TokenPattern = new(
        "(?<comment>//[^\\n]*|/\\*[\\s\\S]*?\\*/|#[^\\n]*|--[^\\n]*|<!--[\\s\\S]*?-->)|(?<string>\"(?:\\\\.|[^\"\\\\\\n])*\"|'(?:\\\\.|[^'\\\\\\n])*'|`(?:\\\\.|[^`\\\\])*`)|(?<number>\\b\\d+(?:\\.\\d+)?\\b)|(?<ident>[A-Za-z_][A-Za-z0-9_]*)|(?<other>[\\s\\S])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, HashSet<string>> Keywords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["csharp"] = Set("using namespace class struct interface record enum public private protected internal static readonly const void var new return if else for foreach while do switch case break continue default true false null async await override virtual abstract sealed partial get set init throw try catch finally out ref in params this base as is typeof nameof where select from let yield lock event delegate string int long double decimal bool float char object byte short uint ulong"),
        ["cpp"] = Set("int float double char bool void auto const constexpr static extern return if else for while do switch case break continue class struct public private protected virtual override namespace using template typename new delete nullptr true false include define"),
        ["java"] = Set("public private protected class interface abstract static final void int long double float boolean char byte short return if else for while do switch case break continue new this super extends implements import package try catch finally throw throws true false null var val fun object when data override open sealed companion"),
        ["kotlin"] = Set("public private protected class interface abstract static final void int long double float boolean char byte short return if else for while do switch case break continue new this super extends implements import package try catch finally throw throws true false null var val fun object when data override open sealed companion"),
        ["python"] = Set("def class return if elif else for while in not and or is None True False import from as with try except finally raise lambda yield global nonlocal pass break continue async await match case self"),
        ["javascript"] = Set("const let var function return if else for while do switch case break continue new this class extends super import export from default async await try catch finally throw typeof instanceof in of true false null undefined static get set"),
        ["typescript"] = Set("const let var function return if else for while do switch case break continue new this class extends super import export from default async await try catch finally throw typeof instanceof in of true false null undefined interface type enum implements public private protected readonly static void string number boolean any unknown never"),
        ["sql"] = Set("SELECT FROM WHERE INSERT INTO VALUES UPDATE SET DELETE JOIN LEFT RIGHT INNER OUTER ON GROUP BY ORDER HAVING LIMIT OFFSET AS AND OR NOT NULL IS IN LIKE CREATE TABLE ALTER DROP PRIMARY KEY FOREIGN REFERENCES UNIQUE INDEX VIEW DISTINCT UNION ALL CASE WHEN THEN ELSE END COUNT SUM AVG MIN MAX"),
        ["json"] = Set("true false null"),
        ["yaml"] = Set("true false null yes no"),
        ["toml"] = Set("true false"),
        ["bash"] = Set("if then else elif fi for while do done case esac function in export local return exit cd echo source"),
        ["powershell"] = Set("function param if elseif else foreach for while do switch return throw try catch finally true false null"),
    };

    private static HashSet<string> Set(string keywords) => new(keywords.Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);

    private static string NormalizeLanguage(string? language) => (language ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "cs" or "c#" or "csharp" => "csharp",
        "c++" or "cc" or "cpp" => "cpp",
        "js" or "javascript" => "javascript",
        "ts" or "typescript" => "typescript",
        "py" or "python" => "python",
        "sh" or "shell" or "bash" => "bash",
        "ps1" or "powershell" or "pwsh" => "powershell",
        "yml" or "yaml" => "yaml",
        "sql" => "sql",
        "json" => "json",
        "xml" or "html" or "xhtml" => "xml",
        "css" => "css",
        "java" => "java",
        "kotlin" or "kt" => "kotlin",
        "toml" => "toml",
        _ => "plain",
    };

    internal static string Highlight(string code, string? language, bool showLineNumbers)
    {
        var normalized = NormalizeLanguage(language);
        HashSet<string>? keywords = normalized switch
        {
            "csharp" => Keywords["csharp"],
            "cpp" => Keywords["cpp"],
            "java" => Keywords["java"],
            "kotlin" => Keywords["kotlin"],
            "python" => Keywords["python"],
            "javascript" => Keywords["javascript"],
            "typescript" => Keywords["typescript"],
            "sql" => Keywords["sql"],
            "json" => Keywords["json"],
            "yaml" => Keywords["yaml"],
            "toml" => Keywords["toml"],
            "bash" => Keywords["bash"],
            "powershell" => Keywords["powershell"],
            _ => null,
        };
        var lines = code.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var builder = new StringBuilder(code.Length + 128);
        for (var lineIndex = 0; lineIndex < lines.Length; lineIndex++)
        {
            builder.Append("<span class=\"scribe-code-line\">");
            if (showLineNumbers)
            {
                builder.Append("<span class=\"scribe-line-number\" aria-hidden=\"true\">")
                    .Append((lineIndex + 1).ToString(System.Globalization.CultureInfo.InvariantCulture))
                    .Append("</span>");
            }

            AppendLine(builder, lines[lineIndex], normalized, keywords);
            builder.Append("</span>");
            if (lineIndex < lines.Length - 1)
            {
                builder.Append('\n');
            }
        }

        return builder.ToString();
    }

    private static void AppendLine(StringBuilder builder, string line, string language, HashSet<string>? keywords)
    {
        if (language is "xml" or "plain" or "css")
        {
            builder.Append(WebUtility.HtmlEncode(line));
            return;
        }

        foreach (Match match in TokenPattern.Matches(line))
        {
            if (match.Groups["comment"].Success)
            {
                var comment = match.Groups["comment"].Value;
                if (language is "csharp" or "javascript" or "typescript" or "java" or "kotlin" or "cpp" && comment.StartsWith('#'))
                {
                    builder.Append(WebUtility.HtmlEncode(comment));
                    continue;
                }

                if (language is "sql" or "bash" or "python" or "powershell" or "yaml" or "toml" && comment.StartsWith("//"))
                {
                    builder.Append(WebUtility.HtmlEncode(comment));
                    continue;
                }

                builder.Append("<span class=\"tok-comment\">").Append(WebUtility.HtmlEncode(comment)).Append("</span>");
            }
            else if (match.Groups["string"].Success)
            {
                builder.Append("<span class=\"tok-string\">").Append(WebUtility.HtmlEncode(match.Value)).Append("</span>");
            }
            else if (match.Groups["number"].Success)
            {
                builder.Append("<span class=\"tok-number\">").Append(match.Value).Append("</span>");
            }
            else if (match.Groups["ident"].Success)
            {
                var identifier = match.Value;
                if (keywords is not null && keywords.Contains(identifier))
                {
                    builder.Append("<span class=\"tok-keyword\">").Append(WebUtility.HtmlEncode(identifier)).Append("</span>");
                }
                else
                {
                    builder.Append(WebUtility.HtmlEncode(identifier));
                }
            }
            else
            {
                builder.Append(WebUtility.HtmlEncode(match.Value));
            }
        }
    }

}
