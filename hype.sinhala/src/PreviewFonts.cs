using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Hype.Sinhala
{
    internal sealed class PreviewFont
    {
        internal string Name;
        internal string Label;
        internal bool Raw;
        internal PreviewFont(string name, string label, bool raw=false)
        {
            Name=name; Label=label; Raw=raw;
        }
    }

    internal sealed class PreviewFonts
    {
        internal readonly List<PreviewFont> Unicode = new List<PreviewFont>();
        internal readonly List<PreviewFont> Legacy = new List<PreviewFont>();
        internal readonly PreviewFont Roman = new PreviewFont("Segoe UI","English keys");
        internal PreviewFont Si, Fm;

        internal PreviewFonts()
        {
            // Keep the exact family name for rendering. FM fonts often have a trailing
            // "x" or a version suffix which is not part of the display name.
            foreach (FontFamily f in Fonts.SystemFontFamilies.OrderBy(p => p.Source,StringComparer.OrdinalIgnoreCase))
            {
                string name=f.Source;
                if (Regex.IsMatch(name,@"^FM[\s\-_.]*[a-z]",RegexOptions.IgnoreCase))
                {
                    string label=Regex.Replace(name,@"^FM[\s\-_.]*","FM ",RegexOptions.IgnoreCase);
                    label=Regex.Replace(label,@"\s+x$","",RegexOptions.IgnoreCase);
                    Legacy.Add(new PreviewFont(name,label));
                }
                else if (Regex.IsMatch(name,@"^(Nirmala|Iskoola|UN[\s\-]|Noto.*Sinhala|Abhaya|Malithi|Yaldevi|Gemunu|.*Sinhala|Bhashita|Dinamina|Potha)",RegexOptions.IgnoreCase))
                {
                    try
                    {
                        GlyphTypeface face;
                        if (new Typeface(f,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal).TryGetGlyphTypeface(out face)
                              && face.CharacterToGlyphMap.ContainsKey(0x0D9A))
                            Unicode.Add(new PreviewFont(name,name));
                    }
                    catch (Exception) { /* Ignore only the unreadable font. */ }
                }
            }
            if (Unicode.Count==0) Unicode.Add(new PreviewFont("Nirmala UI","System Sinhala"));
            Legacy.Add(new PreviewFont("Consolas","Raw codes",true));
            Si=Unicode.FirstOrDefault(x=>x.Name=="Nirmala UI") ?? Unicode[0];
            Fm=Legacy.FirstOrDefault(x=>x.Label.StartsWith("FM Abhaya",StringComparison.OrdinalIgnoreCase))
                ?? Legacy.FirstOrDefault(x=>x.Label.StartsWith("FM Malithi",StringComparison.OrdinalIgnoreCase))
                ?? Legacy[Legacy.Count-1];
        }

        internal static void Apply(TextBox box, PreviewFont face, bool isLegacy, double size)
        {
            box.FontFamily = new FontFamily(face.Name);
            // The visual body of an FM glyph occupies less of its em square.
            box.FontSize = isLegacy && !face.Raw ? Math.Round(size*1.36,1) : size;
            box.SetValue(Block.LineHeightProperty, Math.Ceiling(size*1.92));
            box.SetValue(Block.LineStackingStrategyProperty, LineStackingStrategy.BlockLineHeight);
        }
    }
}
