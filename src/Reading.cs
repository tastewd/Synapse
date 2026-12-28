using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Doc = System.Windows.Documents;

namespace Synapse;

public partial class Shell
{
    static readonly FontFamily Serif = new("Georgia, Cambria, Segoe UI");
    static readonly FontFamily Mono = new("Cascadia Mono, Consolas");
    static readonly MarkdownPipeline MarkdownStyle = new MarkdownPipelineBuilder().DisableHtml().Build();

    TextBlock Reading(Panel parent, string text, int size = 17, bool strong = false)
    {
        var block = T(parent, text, size);
        block.FontFamily = Serif;
        block.FontWeight = strong ? FontWeights.Bold : FontWeights.Normal;
        block.LineHeight = Math.Round(size * 1.45);
        block.Margin = new(0, 0, 0, 12);
        TextOptions.SetTextFormattingMode(block, TextFormattingMode.Ideal);
        return block;
    }

    // Render only text and formatting. Never start a browser, fetch images,
    // interpret HTML or feed model output into a XAML parser.
    static void Inlines(ContainerInline container, Doc.InlineCollection target, int depth = 0)
    {
        if (depth > 32) return;
        foreach (var item in container)
        {
            switch (item)
            {
                case LiteralInline literal:
                    target.Add(new Doc.Run(literal.Content.ToString()));
                    break;
                case LineBreakInline:
                    target.Add(new Doc.LineBreak());
                    break;
                case CodeInline code:
                    target.Add(new Doc.Run(code.Content) { FontFamily = Mono, Background = B("Soft") });
                    break;
                case HtmlEntityInline entity:
                    target.Add(new Doc.Run(entity.Transcoded.ToString()));
                    break;
                case AutolinkInline link:
                    target.Add(new Doc.Run(link.Url));
                    break;
                case ContainerInline nested:
                    Doc.Span span = nested switch
                    {
                        EmphasisInline { DelimiterCount: 2 } => new Doc.Bold(),
                        EmphasisInline => new Doc.Italic(),
                        _ => new Doc.Span()
                    };
                    Inlines(nested, span.Inlines, depth + 1);
                    target.Add(span);
                    break;
            }
        }
    }

    void RichText(Panel parent, string text)
    {
        void Render(ContainerBlock blocks, int indent = 0, string marker = "")
        {
            if (indent > 32) return;
            int number = blocks is ListBlock { IsOrdered: true } list && int.TryParse(list.OrderedStart, out int start) ? start : 1;
            foreach (var block in blocks)
            {
                if (block is ListItemBlock item)
                {
                    Render(item, indent + 1, blocks is ListBlock { IsOrdered: true } ? $"{number++}." : "•");
                    continue;
                }
                if (block is ContainerBlock nested)
                {
                    Render(nested, indent + 1);
                    continue;
                }
                if (block is not LeafBlock leaf) continue;
                if (block is ThematicBreakBlock)
                {
                    parent.Children.Add(new Border { Height = 1, Margin = new(0, 4, 0, 14), Background = B("Edge") });
                    continue;
                }
                bool heading = leaf is HeadingBlock;
                var line = new DockPanel { Margin = new(14 * indent, heading ? 5 : 0, 0, 0) };
                parent.Children.Add(line);
                if (marker != "")
                {
                    var bullet = T(line, marker, 17, "Accent", true);
                    bullet.Margin = new(0, 1, 10, 0);
                    marker = "";
                }
                var body = Reading(line, "", heading ? 20 : 17, heading);
                if (leaf.Inline != null) Inlines(leaf.Inline, body.Inlines);
                else
                {
                    body.Text = leaf.Lines.ToString();
                    body.FontFamily = Mono;
                    body.Background = B("Field");
                    body.Padding = new(12);
                }
            }
        }
        Render(Markdown.Parse(text, MarkdownStyle));
    }
}
