using Ganss.Xss;
using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using MyWebSite.Models;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MyWebSite.Classes
{
    // Markdown -> safe HTML for blog posts. Rendered once when a post is saved (stored in BlogPost.ContentHtml),
    // so page views never parse Markdown. Raw HTML is allowed in the Markdown (admin-only input), but the whole
    // output goes through an allow-list sanitizer: no scripts, event handlers, styles, forms or frames survive.
    public static class BlogMarkdown
    {
        private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
            .UseAutoIdentifiers(Markdig.Extensions.AutoIdentifiers.AutoIdentifierOptions.GitHub)
            .UsePipeTables()
            .UseEmphasisExtras()
            .UseTaskLists()
            .UseAutoLinks()
            .UseListExtras()
            .Build();

        private static readonly string[] AllowedTags =
        {
            "h1", "h2", "h3", "h4", "h5", "h6", "p", "br", "hr", "blockquote", "pre", "code", "kbd",
            "strong", "em", "b", "i", "del", "s", "ins", "mark", "sub", "sup", "small",
            "ul", "ol", "li", "input", "a", "img",
            "table", "thead", "tbody", "tfoot", "tr", "th", "td", "caption",
            // Raw HTML written in the post (Markdown allows it): layout/semantic tags only, no scripts, styles, forms or frames.
            "div", "span", "details", "summary", "figure", "figcaption", "abbr", "dl", "dt", "dd", "u", "q", "cite", "var", "samp", "time"
        };

        private static readonly string[] AllowedAttributes =
        {
            "href", "src", "alt", "title", "id", "class", "align", "start", "type", "checked", "disabled",
            "target", "rel", "loading", "decoding", "open", "colspan", "rowspan", "width", "height", "datetime"
        };

        private static readonly Regex SafeClass = new(@"^(language-[a-z0-9#+\-]{1,30}|task-list-item|task-list-item-checkbox|contains-task-list)$", RegexOptions.Compiled);

        private static HtmlSanitizer CreateSanitizer()
        {
            HtmlSanitizer s = new();
            s.AllowedTags.Clear();
            foreach (string t in AllowedTags) s.AllowedTags.Add(t);
            s.AllowedAttributes.Clear();
            foreach (string a in AllowedAttributes) s.AllowedAttributes.Add(a);
            s.AllowedCssProperties.Clear();
            s.AllowedAtRules.Clear();
            s.AllowedSchemes.Clear();
            s.AllowedSchemes.Add("http");
            s.AllowedSchemes.Add("https");
            s.AllowedSchemes.Add("mailto");
            s.AllowDataAttributes = false;
            s.PostProcessNode += (_, e) =>
            {
                if (e.Node is not AngleSharp.Dom.IElement el) return;
                // class: only Markdig's code-language and task-list classes survive.
                string? cls = el.GetAttribute("class");
                if (cls != null)
                {
                    string kept = string.Join(' ', cls.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(c => SafeClass.IsMatch(c)));
                    if (kept.Length == 0) el.RemoveAttribute("class"); else el.SetAttribute("class", kept);
                }
                switch (el.LocalName)
                {
                    case "a":
                        string href = el.GetAttribute("href") ?? string.Empty;
                        if (IsExternal(href))
                        {
                            el.SetAttribute("target", "_blank");
                            el.SetAttribute("rel", "nofollow noopener noreferrer");
                        }
                        else
                        {
                            el.RemoveAttribute("target");
                            el.RemoveAttribute("rel");
                        }
                        break;
                    case "img":
                        el.SetAttribute("loading", "lazy");
                        el.SetAttribute("decoding", "async");
                        break;
                    case "input":
                        // Task list checkboxes only, read-only.
                        if (!string.Equals(el.GetAttribute("type"), "checkbox", StringComparison.OrdinalIgnoreCase)) el.Remove();
                        else el.SetAttribute("disabled", "disabled");
                        break;
                }
            };
            return s;
        }

        // HtmlSanitizer is not documented as thread-safe: one instance per thread.
        private static readonly ThreadLocal<HtmlSanitizer> Sanitizer = new(CreateSanitizer);

        private static bool IsExternal(string href)
        {
            if (!href.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !href.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return false;
            return SiteInfo.BaseUrl.Length == 0 || !href.StartsWith(SiteInfo.BaseUrl, StringComparison.OrdinalIgnoreCase);
        }

        public sealed record Result(string Html, List<BlogTocItem> Toc, int WordCount, short ReadingMinutes);

        public static Result Render(string? markdown)
        {
            markdown ??= string.Empty;
            MarkdownDocument doc = Markdown.Parse(markdown, Pipeline);
            string html = doc.ToHtml(Pipeline);
            html = Sanitizer.Value!.Sanitize(html);

            List<BlogTocItem> toc = new();
            foreach (HeadingBlock h in doc.Descendants<HeadingBlock>())
            {
                if (h.Level is < 2 or > 3) continue;
                string? id = h.GetAttributes().Id;
                string text = InlineText(h.Inline);
                if (!string.IsNullOrEmpty(id) && text.Length > 0)
                    toc.Add(new BlogTocItem { Level = h.Level, Id = id, Text = text });
            }

            int words = CountWords(Markdown.ToPlainText(markdown, Pipeline));
            short minutes = (short)Math.Clamp((int)Math.Ceiling(words / 200.0), 1, 600);
            return new Result(html, toc, words, minutes);
        }

        private static string InlineText(ContainerInline? inline)
        {
            if (inline == null) return string.Empty;
            StringBuilder sb = new();
            foreach (Inline i in inline.Descendants<Inline>())
            {
                if (i is LiteralInline lit) sb.Append(lit.Content.ToString());
                else if (i is CodeInline code) sb.Append(code.Content);
            }
            return sb.ToString().Trim();
        }

        private static int CountWords(string text)
            => Regex.Matches(text, @"[\p{L}\p{N}_#+.]+").Count;

        // Media ids referenced by the post (images: /img/blog/{id}, files: /Blog/dosya/{id}).
        private static readonly Regex MediaRef = new(@"/(?:img/blog|Blog/dosya)/(\d{1,9})", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static List<int> ReferencedMediaIds(string? markdown)
            => MediaRef.Matches(markdown ?? string.Empty).Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)).Distinct().ToList();

        // URL slug: Turkish letters transliterated, everything else reduced to a-z, 0-9 and single hyphens.
        public static string Slugify(string? text, int maxLength = MyWebSite.Business.BlogRules.SlugMax)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            StringBuilder sb = new(text.Length + 16);
            foreach (char ch in text.Trim())
            {
                switch (ch)
                {
                    case 'ç': case 'Ç': sb.Append('c'); break;
                    case 'ğ': case 'Ğ': sb.Append('g'); break;
                    case 'ı': case 'I': case 'İ': case 'i': sb.Append('i'); break;
                    case 'ö': case 'Ö': sb.Append('o'); break;
                    case 'ş': case 'Ş': sb.Append('s'); break;
                    case 'ü': case 'Ü': sb.Append('u'); break;
                    case '#': sb.Append("sharp"); break;
                    case '+': sb.Append("plus"); break;
                    // Apostrophes are dropped, not turned into a hyphen: "Server'da" -> "serverda".
                    case '\'': case '’': case '‘': case 'ʼ': case '´': case '`': break;
                    default: sb.Append(char.ToLowerInvariant(ch)); break;
                }
            }
            string normalized = sb.ToString().Normalize(NormalizationForm.FormD);
            StringBuilder outSb = new(normalized.Length);
            bool dash = false;
            foreach (char ch in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                if (ch is >= 'a' and <= 'z' or >= '0' and <= '9') { outSb.Append(ch); dash = false; }
                else if (!dash && outSb.Length > 0) { outSb.Append('-'); dash = true; }
            }
            string slug = outSb.ToString().Trim('-');
            if (slug.Length > maxLength) slug = slug[..maxLength].TrimEnd('-');
            return slug;
        }

        // "C#, SQL Server, .NET" -> distinct (Name, Slug) pairs, max 10.
        public static List<(string Name, string Slug)> ParseTags(string? tags)
        {
            List<(string Name, string Slug)> list = new();
            if (string.IsNullOrWhiteSpace(tags)) return list;
            foreach (string raw in tags.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                string name = Regex.Replace(raw, @"\s+", " ");
                if (name.Length > 50) name = name[..50].Trim();
                string slug = Slugify(name, 60);
                if (slug.Length == 0 || list.Any(t => t.Slug == slug)) continue;
                list.Add((name, slug));
                if (list.Count == 10) break;
            }
            return list;
        }
    }
}
